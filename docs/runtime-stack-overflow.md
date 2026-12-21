# Catchable stack overflow

NCLR changes CoreCLR so a stack overflow is raised as a normal, catchable managed `StackOverflowException`. The behavior follows the JVM model used by Java Minecraft: deep recursion throws at the overflow point, a surrounding `try/catch` runs on the catcher's own stack, and the process keeps running. There is no vectored-exception-handler fallback; the check is part of the generated code and the exception is dispatched through the managed exception machinery.

This page covers why NacreCraft needs catchable stack overflow, how NCLR implements it, and the current limits. The runtime overview is in [NCLR](./runtime.md).

## Why NacreCraft needs it

Minecraft Java's original update-suppressor mechanism depends on a recursive block/update path reaching the stack limit and being delivered as a stack overflow that the surrounding game logic can catch and recover from: the exception interrupts the runaway update cascade and lets the server continue rather than abandoning the process. Stock CoreCLR does not provide that behavior. On a stock runtime a stack overflow is a fatal execution-engine condition; managed handlers cannot run and the process exits. For NacreCraft, which implements Minecraft's behavior in C# on CoreCLR, that makes the vanilla update-suppressor mechanism impossible to reproduce and also means any runaway recursion in kernel or mod code can terminate the server or client. NCLR adds the missing catchable stack-overflow contract so managed code can observe the overflow, run handlers and continue.

## Components

| Component | File | Change |
| --- | --- | --- |
| JIT | `src/coreclr/jit/codegenxarch.cpp` | Root prologues with a frame emit `lea r11, [rsp-frameSize]` and call `JIT_StackProbe` before the frame is established. |
| JIT helper | `src/coreclr/vm/amd64/JitHelpers_Fast.asm` (Windows), `src/coreclr/vm/amd64/jithelpers_fast.S` (Linux) | `JIT_StackProbe` has an unwindable frame, preserves the volatile registers the JIT assumes remain preserved, aligns `rsp` before entering the VM, and has a cold path that captures a `CONTEXT` and dispatches the exception. The Linux version uses a fixed `rbp` CFA, preserves the SysV volatile GPRs and `xmm0`-`xmm15`, corrects the captured `RBP`, and keeps the `rsp`-advancing probe loop. |
| VM, limit check | `src/coreclr/vm/excep.cpp` | `JIT_StackLimitCheck(frameLow)` compares the new frame low against the thread soft limit. `JIT_StackOverflowDispatch(ctx, ip, sp)` attributes the exception to the caller, unwinds one frame and dispatches the preallocated `StackOverflowException`. `NC_STACK_RESERVE_KB` configures the reserve. |
| VM, catch dispatch | `src/coreclr/vm/exceptionhandling.cpp` | `CallCatchFunclet` runs the catch funclet of the preallocated exception on the catcher frame's stack (`NC_CallEHFuncletOnStack`), after materializing the catcher's nonvolatile registers into the context. Normal exceptions keep the original path. |
| VM, assembly helper | `src/coreclr/vm/amd64/AsmHelpers.asm` (Windows), `src/coreclr/vm/amd64/asmhelpers.S` (Linux) | `NC_CallEHFuncletOnStack` switches to the catcher frame's SP, calls `CallEHFunclet`, then restores the original stack. |
| VM, header | `src/coreclr/vm/excep.h` | Declaration used by the catch path. |
| CoreLib | - | Unchanged. The exception type remains `System.StackOverflowException`. |

## How a stack overflow is handled

1. **Soft limit.** Each thread has a soft limit at `m_CacheStackLimit + reserve`. The reserve is the shadow zone kept for exception dispatch and the catch body. The default is 384 KB, configurable in KB through `NC_STACK_RESERVE_KB`, and capped at half of the thread stack.
2. **Prologue check.** Before a frame is established, the JIT compares `frameLow = rsp - frameSize` with the soft limit. Crossing it raises the **preallocated** `StackOverflowException`, so the failing path does not allocate or load resources and cannot overflow again.
3. **Caller attribution.** The checked method has no frame yet, so the exception context is the caller's call site: the return address and the caller's SP. `VirtualUnwindCallFrame` moves one frame out, which keeps the overflowing frame out of the stack trace and lets the caller's `try/catch` handle the exception.
4. **Context captured in assembly.** The `CONTEXT` must be captured while the nonvolatile registers still hold the managed caller's values. Capturing it inside the C++ helper records the helper's own temporaries (observed: `R15` holding the fault IP), which corrupts the native call chain when the context is restored.
5. **Catch on the catcher's stack.** CoreCLR funclets normally run on the throwing stack. For this exception a JIT-compiled catch funclet outside CoreLib is invoked on the catcher frame's stack, so the catch body has the stack space of its own frame and the funclet's physical layout matches its `CallerStackFrame`. CoreLib catches and ReadyToRun funclets (including the reflection invoker's wrapping catch) keep the regular throwing-stack invocation; the reserve provides room for their catch body and for any exception it throws.
6. **Nonvolatile registers materialized first.** Reusing the stack below the catcher frame overwrites the slots where the catcher saved `rbp`, `rbx` and `r12`-`r15`. Those registers are materialized into the context before the funclet runs, and the context pointers are redirected to the context so GC stack walks read the correct values.
7. **Suppression during dispatch.** While the exception is dispatched the JIT check returns immediately, so the dispatcher's own prologues cannot raise a nested overflow. The flag is cleared before the catch funclet runs. Funclet prologues never carry the check.

## Behavior

- A stack overflow from deep recursion is caught by `catch (StackOverflowException)` or `catch (Exception)`.
- Repeated overflows, `GC.Collect()` inside the catch, writes to locals and return values from the catch, and `localloc` frames all work.
- A catch above a `System.Reflection.MethodBase.Invoke` frame works: the reflection invoker's ReadyToRun catch runs on the throwing stack and wraps the overflow in `TargetInvocationException`, which the caller can catch.
- `Exception.StackTrace` for the preallocated exception is `null`. CoreCLR intentionally skips stack-trace capture for stack overflow, and NCLR keeps that behavior.
- The dedicated server starts on NCLR and reaches its main loop, listening on port 25565.
- Normal exceptions are unaffected: their funclets still run on the throwing stack.
- Linux x64 passes the same test set as Windows x64: direct and repeated overflows, `GC.Collect()` inside the catch, catch return values, reflection invocation and a `NC_STACK_RESERVE_KB=16` reserve-floor run.

## Configuration

`NC_STACK_RESERVE_KB` sets the reserve above the guard page in kilobytes. The default is 384; the value is capped at half of the thread stack and read once per process.

```powershell
$env:NC_STACK_RESERVE_KB = "512"
```

## Limits

- The assembly pieces currently cover Windows x64 and Linux x64; macOS and arm64 ports are not implemented.
- The prologue check covers managed root frames with a fixed frame. Dynamic stack allocation (`localloc`) is not checked separately, and a stack overflow in native code still takes the CLR's fatal guard-page path.
- `finally` and `filter` funclets still run on the throwing stack; only the catch funclet is moved.
- Only JIT-compiled catch funclets outside CoreLib get the catcher-stack layout. ReadyToRun catches (CoreLib and the reflection invoker) run on the throwing stack and rely on the reserve.
- The check is a call per frame. Inlining it as a compare-and-branch with a cold stub is future work.
- Debugger, profiler and thread-pool interactions have not been fully validated.
- The runtime is applied per application. The system-wide .NET installation is not replaced.

For the second NCLR capability, see [Startup static optimization](./runtime-startup-optimization.md).
