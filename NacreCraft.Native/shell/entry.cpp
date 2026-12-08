//Entry point of the NacreCraft native layer
//The CLR loads this library as a profiler when the CORECLR_* environment variables are present, which happens before
//any managed code in the process has run; that makes the first callback the right place to install the handler that
//watches for a stack overflow, and nothing here needs the managed side to be up yet

#include <atomic>
#include <cstdint>
#include <cstdio>
#include <cstdlib>
#include <cstring>
#include <cwchar>
#include <map>
#include <mutex>
#include <string>
#include <utility>
#include <unknwn.h>
#include <cor.h>
#include <corprof.h>

#include "com_base.h"

//Wide literals have to match the platform's WCHAR: wchar_t is two bytes on Windows and four elsewhere, while the
//coreclr PAL spells WCHAR as char16_t outside Windows
#ifdef _WIN32
#define NC_WIDE(text) L##text
#else
#define NC_WIDE(text) u##text
#endif

//The CLSID the CORECLR_PROFILER variable must carry
//ProfilerRelaunch writes the same value on the managed side and the two have to stay in step
static const GUID ClsidNacreCraftNative = {
    0x2B5F8D34, 0x6C1A, 0x4E27, {0x9B, 0x3D, 0x52, 0xE8, 0x71, 0x4A, 0xC6, 0x18}};

static const IID IidCorProfilerInfo = {
    0x28B5557D, 0x3F3F, 0x48B4, {0x90, 0xB2, 0x5F, 0x9E, 0xEA, 0x2F, 0x6C, 0x48}};
static const IID IidMetaDataImport = {
    0x7DAC8207, 0xD3AE, 0x4C75, {0x9B, 0x67, 0x92, 0x80, 0x1A, 0x49, 0x7D, 0x44}};
static const IID IidMetaDataEmit = {
    0xBA3FEE4C, 0xECB9, 0x4E41, {0x83, 0xB7, 0x18, 0x3F, 0xA4, 0x1C, 0xD8, 0x59}};
//The reference table is not on the plain import; that interface only offers it through this one
static const IID IidMetaDataAssemblyImport = {
    0xEE62470B, 0xE94B, 0x424E, {0x9B, 0x7C, 0x2F, 0x00, 0xC9, 0x24, 0x9F, 0x93}};
//ReJIT only exists from the seventh revision of the profiling interface on
static const IID IidProfilerInfo7 = {
    0x9AEECC0D, 0x63E0, 0x4187, {0x8C, 0x00, 0xE3, 0x12, 0xF5, 0x03, 0xF6, 0x63}};

//IIDs are written out as file-local constants instead of __uuidof, which is an MSVC extension that cannot see the uuid
//of interfaces the platform headers only declare; spelling them out avoids depending on any external symbol
static const IID IidUnknown = {
    0x00000000, 0x0000, 0x0000, {0xC0, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x46}};
static const IID IidClassFactory = {
    0x00000001, 0x0000, 0x0000, {0xC0, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x46}};
static const IID IidProfilerCallback = {
    0x176FBED1, 0xA55C, 0x4796, {0x98, 0xCA, 0xA9, 0xDA, 0x0E, 0xF8, 0x83, 0xE7}};
static const IID IidProfilerCallback2 = {
    0x8A8CC829, 0xCCF2, 0x49FE, {0xBB, 0xAE, 0x0F, 0x02, 0x22, 0x28, 0x07, 0x1A}};
static const IID IidProfilerCallback3 = {
    0x4FD2ED52, 0x7731, 0x4B8D, {0x94, 0x69, 0x03, 0xD2, 0xCC, 0x30, 0x86, 0xC5}};
static const IID IidProfilerCallback4 = {
    0x7B63B2E3, 0x107D, 0x4D48, {0xB2, 0xF6, 0xF6, 0x1E, 0x22, 0x94, 0x70, 0xD2}};
static const IID IidProfilerCallback5 = {
    0x8DFBA405, 0x8C9F, 0x45F8, {0xBF, 0xFA, 0x83, 0xB1, 0x4C, 0xEF, 0x78, 0xB5}};
static const IID IidProfilerCallback6 = {
    0xFC13DF4B, 0x4448, 0x4F4F, {0x95, 0x0C, 0xBA, 0x8D, 0x19, 0xD0, 0x0C, 0x36}};
static const IID IidProfilerCallback7 = {
    0xF76A2DBA, 0x1D52, 0x4539, {0x86, 0x6C, 0x2A, 0xA5, 0x18, 0xF9, 0xEF, 0xC3}};
static const IID IidProfilerCallback8 = {
    0x5BED9B15, 0xC079, 0x4D47, {0xBF, 0xE2, 0x21, 0x5A, 0x14, 0x0C, 0x07, 0xE0}};
static const IID IidProfilerCallback9 = {
    0x27583EC3, 0xC8F5, 0x482F, {0x80, 0x52, 0x19, 0x4B, 0x8C, 0xE4, 0x70, 0x5A}};
static const IID IidProfilerCallback10 = {
    0xCEC5B60E, 0xC69C, 0x495F, {0x87, 0xF6, 0x84, 0xD2, 0x8E, 0xE1, 0x6F, 0xFB}};

//SameIid compares two interface ids byte by byte
static bool SameIid(REFIID left, const IID& right)
{
    return memcmp(&left, &right, sizeof(IID)) == 0;
}

//The Rust side owns every decision; the shell only marshals
extern "C" {
int32_t ncn_on_initialize(void* profiler_info_unknown);
void ncn_on_shutdown();
void ncn_on_module_load_finished(uint64_t module_id, int32_t hr_status);
void ncn_on_module_unload_started(uint64_t module_id);
int32_t ncn_on_get_rejit_parameters(uint64_t module_id, uint32_t method_def, void* function_control);
void ncn_on_module_seen(const char* simple_name, int32_t ecosystem_reference);
int32_t ncn_com_get_class_object(const GUID* rclsid, const GUID* riid, void** ppv_object);
int32_t ncn_com_can_unload_now();
}

//The profiling interface, kept for the lifetime of the process
//SetEventMask has to be called from Initialize and the callbacks arrive on runtime threads afterwards
static ICorProfilerInfo* g_profiler_info = nullptr;

//A second reference, to the revision that carries ReJIT
//It is taken from the same object during Initialize and released the same way
static ICorProfilerInfo7* g_profiler_info7 = nullptr;

//Set once Shutdown starts: the runtime can still deliver a module notification after that, and both interfaces are
//released by then, so every callback that would use them has to look at this first
static std::atomic<bool> g_shutting_down{false};

//BuildProfilerEventMask decides what the runtime is asked to report
//
//A process has exactly one profiler, so there is one mask, and setting it twice would have the later call replace the
//earlier one and silently switch that side off. The union is therefore built here and set once.
//
//Module loads carry the assembly list the crash report shows and the names the rewrite engine matches requests
//against. JIT notifications are not requested: the machine-code stack guard that used them is gone, and overflow
//capture belongs to the runtime.
//
//ReJIT stays off unless NCN_REJIT asks for it, because the runtime refuses ENABLE_REJIT unless ReadyToRun images are
//given up alongside it and that is where the cost is: corprof.idl spells DISABLE_ALL_NGEN_IMAGES out as keeping every
//NGEN image from loading, so the whole framework falls back to JIT. The level generator spends most of its time inside
//framework code, which makes that trade pure loss while nothing asks for a rewrite
static DWORD BuildProfilerEventMask()
{
    DWORD mask = COR_PRF_MONITOR_MODULE_LOADS;

    const char* rejit = std::getenv("NCN_REJIT");
    if (rejit != nullptr && rejit[0] != '\0' && std::strcmp(rejit, "0") != 0)
        mask |= COR_PRF_ENABLE_REJIT | COR_PRF_DISABLE_ALL_NGEN_IMAGES;

    return mask;
}

//SetProfilerMask enables the combined mask and reports whether the runtime took it
//A failure costs the crash report's assembly list and every runtime rewrite, so it is surfaced rather than swallowed
static bool SetProfilerMask()
{
    if (g_profiler_info == nullptr)
        return false;

    const HRESULT hr = g_profiler_info->SetEventMask(BuildProfilerEventMask());
    return SUCCEEDED(hr);
}

//The prefix every assembly of this ecosystem carries
static const WCHAR EcosystemNamePrefix[] = NC_WIDE("NacreCraft");
static const size_t EcosystemNamePrefixLength = 8;

//How much room is given to one referenced assembly name while the reference table is walked
static const ULONG AssemblyRefNameCapacity = 256;

//Whether a module's assembly references this ecosystem, worked out once per module
//Reading the metadata is not free and the answer never changes for a module
static std::map<ModuleID, bool> g_ecosystem_modules;
static std::mutex g_ecosystem_modules_mutex;

//HasEcosystemReference reports whether a module's assembly references anything from this ecosystem
//The crash report uses it to separate the kernel and mod assemblies from unrelated libraries
static bool HasEcosystemReference(ModuleID moduleId)
{
    {
        std::lock_guard<std::mutex> guard(g_ecosystem_modules_mutex);
        const auto found = g_ecosystem_modules.find(moduleId);
        if (found != g_ecosystem_modules.end())
            return found->second;
    }

    bool referenced = false;
    IMetaDataImport* import = nullptr;
    if (SUCCEEDED(g_profiler_info->GetModuleMetaData(
            moduleId, ofRead, IidMetaDataImport, reinterpret_cast<IUnknown**>(&import))))
    {
        //The reference table hangs off the assembly import, which the plain import hands over on request
        IMetaDataAssemblyImport* assemblyImport = nullptr;
        if (SUCCEEDED(import->QueryInterface(
                IidMetaDataAssemblyImport, reinterpret_cast<void**>(&assemblyImport))))
        {
            HCORENUM enumerator = nullptr;
            mdAssemblyRef refs[16];
            ULONG count = 0;

            //The name is only reported as long as there is room, and a shorter buffer would silently truncate, so the
            //result is compared as a prefix rather than as a whole name
            while (!referenced &&
                   SUCCEEDED(assemblyImport->EnumAssemblyRefs(&enumerator, refs, 16, &count)) &&
                   count > 0)
            {
                for (ULONG i = 0; i < count; i++)
                {
                    WCHAR refName[AssemblyRefNameCapacity];
                    ULONG refNameLength = 0;
                    if (FAILED(assemblyImport->GetAssemblyRefProps(
                            refs[i], nullptr, nullptr, refName, AssemblyRefNameCapacity, &refNameLength,
                            nullptr, nullptr, nullptr, nullptr)))
                        continue;

                    //Compared by hand: wcsncmp takes wchar_t, while WCHAR is char16_t outside Windows
                    bool samePrefix = refNameLength >= EcosystemNamePrefixLength;
                    for (size_t k = 0; samePrefix && k < EcosystemNamePrefixLength; k++)
                        samePrefix = refName[k] == EcosystemNamePrefix[k];

                    if (samePrefix)
                    {
                        referenced = true;
                        break;
                    }
                }

                count = 0;
            }

            assemblyImport->CloseEnum(enumerator);
            assemblyImport->Release();
        }

        import->Release();
    }

    {
        std::lock_guard<std::mutex> guard(g_ecosystem_modules_mutex);
        g_ecosystem_modules[moduleId] = referenced;
    }

    return referenced;
}

//AssemblySimpleNameOf copies the simple name of the module's assembly, answering false when it cannot be read
//The name is taken from the assembly rather than the file path: a mod can be handed to the runtime as a byte array,
//which leaves the module with no path at all, while its assembly name is present however it was loaded
static bool AssemblySimpleNameOf(ModuleID moduleId, char* buffer, int capacity)
{
    AssemblyID assemblyId = 0;
    if (FAILED(g_profiler_info->GetModuleInfo(moduleId, nullptr, 0, nullptr, nullptr, &assemblyId)))
        return false;

    WCHAR assemblyName[512];
    ULONG nameLength = 0;
    AppDomainID appDomainId = 0;
    ModuleID manifestModuleId = 0;
    if (FAILED(g_profiler_info->GetAssemblyInfo(
            assemblyId, 512, &nameLength, assemblyName, &appDomainId, &manifestModuleId)))
        return false;

    //Assembly names are ASCII; anything else is written as a placeholder rather than mistranslated
    int length = 0;
    for (const WCHAR* cursor = assemblyName; *cursor != NC_WIDE('\0') && length + 1 < capacity; cursor++)
        buffer[length++] = (*cursor < 128) ? static_cast<char>(*cursor) : '?';
    buffer[length] = '\0';
    return length > 0;
}

//ReportModuleSeen hands one loaded assembly to the crash report's assembly list
static void ReportModuleSeen(ModuleID moduleId)
{
    char simpleName[256];
    if (!AssemblySimpleNameOf(moduleId, simpleName, static_cast<int>(sizeof(simpleName))))
        return;

    ncn_on_module_seen(simpleName, HasEcosystemReference(moduleId) ? 1 : 0);
}

namespace nacrecraft_native {

//IUnknown: the count never reaches zero for destruction
//The profiler lives until the process ends, so tearing it down during shutdown cannot cause trouble
ULONG STDMETHODCALLTYPE ComBase::AddRef()
{
    return ++ref_count_;
}

ULONG STDMETHODCALLTYPE ComBase::Release()
{
    return --ref_count_;
}

HRESULT STDMETHODCALLTYPE ComBase::QueryInterface(REFIID riid, void** ppvObject)
{
    if (ppvObject == nullptr)
        return E_POINTER;

    const bool known =
        SameIid(riid, IidUnknown) ||
        SameIid(riid, IidProfilerCallback) ||
        SameIid(riid, IidProfilerCallback2) ||
        SameIid(riid, IidProfilerCallback3) ||
        SameIid(riid, IidProfilerCallback4) ||
        SameIid(riid, IidProfilerCallback5) ||
        SameIid(riid, IidProfilerCallback6) ||
        SameIid(riid, IidProfilerCallback7) ||
        SameIid(riid, IidProfilerCallback8) ||
        SameIid(riid, IidProfilerCallback9) ||
        SameIid(riid, IidProfilerCallback10);

    if (!known)
    {
        *ppvObject = nullptr;
        return E_NOINTERFACE;
    }

    *ppvObject = static_cast<ICorProfilerCallback10*>(this);
    AddRef();
    return S_OK;
}

//Profiler overrides the lifecycle callbacks and the module notifications the crash report and rewrite engine need
//Everything else stays on the generated defaults because this profiler subscribes to nothing else
class Profiler final : public ComBase {
public:
    HRESULT STDMETHODCALLTYPE Initialize(IUnknown* pICorProfilerInfoUnk) override
    {
        //The profiling interface is taken here and held; the runtime only offers it during this call
        HRESULT hr = E_FAIL;
        if (pICorProfilerInfoUnk != nullptr)
        {
            hr = pICorProfilerInfoUnk->QueryInterface(IidCorProfilerInfo, reinterpret_cast<void**>(&g_profiler_info));

            //The rewrite engine needs the seventh revision, reached from the same object; a runtime that does not
            //offer it leaves that pointer null, which costs runtime rewrites and nothing else
            pICorProfilerInfoUnk->QueryInterface(IidProfilerInfo7, reinterpret_cast<void**>(&g_profiler_info7));
        }

        //The interface is forwarded untouched as well; the Rust side keeps it in case a later module needs it
        const int32_t result = ncn_on_initialize(pICorProfilerInfoUnk);
        if (result != 0)
            return E_FAIL;

        //The mask carries module loads, which feed the crash report's assembly list and the rewrite engine; a runtime
        //that refuses it leaves both without events, and the process still runs
        (void)hr;
        SetProfilerMask();
        return S_OK;
    }

    HRESULT STDMETHODCALLTYPE Shutdown() override
    {
        g_shutting_down.store(true);
        ncn_on_shutdown();

        if (g_profiler_info7 != nullptr)
        {
            g_profiler_info7->Release();
            g_profiler_info7 = nullptr;
        }

        if (g_profiler_info != nullptr)
        {
            g_profiler_info->Release();
            g_profiler_info = nullptr;
        }

        return S_OK;
    }

    //ModuleLoadFinished feeds two things: the assembly list in the crash report and the rewrite engine's module index
    //Requests wait on the latter: a module that is not loaded cannot be looked up and its name is not even known
    HRESULT STDMETHODCALLTYPE ModuleLoadFinished(ModuleID moduleId, HRESULT hrStatus) override
    {
        ncn_on_module_load_finished(static_cast<uint64_t>(moduleId), static_cast<int32_t>(hrStatus));
        if (SUCCEEDED(hrStatus))
            ReportModuleSeen(moduleId);
        return S_OK;
    }

    HRESULT STDMETHODCALLTYPE ModuleUnloadStarted(ModuleID moduleId) override
    {
        ncn_on_module_unload_started(static_cast<uint64_t>(moduleId));
        return S_OK;
    }

    //GetReJITParameters is the moment a runtime rewrite actually happens: the runtime is waiting for the new IL
    HRESULT STDMETHODCALLTYPE GetReJITParameters(ModuleID moduleId, mdMethodDef methodId,
                                                 ICorProfilerFunctionControl* pFunctionControl) override
    {
        if (g_shutting_down.load())
            return E_FAIL;

        return ncn_on_get_rejit_parameters(static_cast<uint64_t>(moduleId), static_cast<uint32_t>(methodId),
                                           pFunctionControl) == 0
                   ? S_OK
                   : E_FAIL;
    }
};

//ClassFactory builds the Profiler when the CLR asks for one
class ClassFactory final : public IClassFactory {
public:
    HRESULT STDMETHODCALLTYPE QueryInterface(REFIID riid, void** ppvObject) override
    {
        if (ppvObject == nullptr)
            return E_POINTER;
        if (SameIid(riid, IidUnknown) || SameIid(riid, IidClassFactory))
        {
            *ppvObject = static_cast<IClassFactory*>(this);
            AddRef();
            return S_OK;
        }
        *ppvObject = nullptr;
        return E_NOINTERFACE;
    }

    ULONG STDMETHODCALLTYPE AddRef() override
    {
        return ++ref_count_;
    }

    ULONG STDMETHODCALLTYPE Release() override
    {
        const ULONG count = --ref_count_;
        if (count == 0)
            delete this;
        return count;
    }

    HRESULT STDMETHODCALLTYPE CreateInstance(IUnknown* pUnkOuter, REFIID riid, void** ppvObject) override
    {
        if (ppvObject == nullptr)
            return E_POINTER;
        *ppvObject = nullptr;
        if (pUnkOuter != nullptr)
            return CLASS_E_NOAGGREGATION;

        auto* profiler = new (std::nothrow) Profiler();
        if (profiler == nullptr)
            return E_OUTOFMEMORY;

        const HRESULT hr = profiler->QueryInterface(riid, ppvObject);
        profiler->Release();
        return hr;
    }

    HRESULT STDMETHODCALLTYPE LockServer(BOOL fLock) override
    {
        (void)fLock;
        return S_OK;
    }

private:
    std::atomic<ULONG> ref_count_{1};
};

}

//The C++ side only implements; the exported names are produced by the Rust side, see lib.rs
extern "C" int32_t ncn_com_get_class_object(const GUID* rclsid, const GUID* riid, void** ppv_object)
{
    if (ppv_object == nullptr)
        return E_POINTER;

    if (rclsid == nullptr || !SameIid(*rclsid, ClsidNacreCraftNative))
        return CLASS_E_CLASSNOTAVAILABLE;

    auto* factory = new (std::nothrow) nacrecraft_native::ClassFactory();
    if (factory == nullptr)
        return E_OUTOFMEMORY;

    const HRESULT hr = factory->QueryInterface(*riid, ppv_object);
    factory->Release();
    return hr;
}

//---- façade for the rewrite engine ----
//The Rust side reaches the profiling API only through these; no COM is written over there
//
//Every one of them goes through the seventh revision, because that is the one the rewrite engine is built on and it
//inherits everything the earlier ones offered. A runtime that did not hand it over leaves the pointer null, and each
//call then fails on its own rather than taking the layer down

//WCHAR is wchar_t on Windows and char16_t elsewhere, so wide text is stored under this alias throughout
using WideString = std::basic_string<WCHAR>;

//ToWide widens an ASCII name byte by byte
//No platform API is used, which keeps the same code working on every target
static WideString ToWide(const char* text)
{
    WideString wide;
    if (text == nullptr)
        return wide;
    for (const char* cursor = text; *cursor != '\0'; ++cursor)
        wide.push_back(static_cast<WCHAR>(static_cast<unsigned char>(*cursor)));
    return wide;
}

//ncn_get_module_name spells out the name a request is matched against
//
//The assembly name is taken rather than the module path: an assembly handed to the runtime as a byte array leaves its
//module with no path at all, while its assembly name is present however it was loaded. The managed side can only name
//the same thing, which is what makes the two sides meet
extern "C" int32_t ncn_get_module_name(uint64_t module_id, char* buffer, uint32_t capacity)
{
    if (g_profiler_info7 == nullptr || buffer == nullptr || capacity == 0)
        return -1;

    AssemblyID assembly_id = 0;
    if (FAILED(g_profiler_info7->GetModuleInfo(static_cast<ModuleID>(module_id), nullptr, 0, nullptr, nullptr,
                                               &assembly_id)))
        return -1;

    WCHAR name[512] = {};
    ULONG length = 0;
    AppDomainID app_domain_id = 0;
    ModuleID manifest_module_id = 0;
    if (FAILED(g_profiler_info7->GetAssemblyInfo(assembly_id, 512, &length, name, &app_domain_id,
                                                 &manifest_module_id)))
        return -1;

    uint32_t index = 0;
    for (; name[index] != 0 && index + 1 < capacity; ++index)
        buffer[index] = static_cast<char>(name[index]);
    buffer[index] = '\0';
    return 0;
}

//ncn_find_method looks a method up by type and method name inside one module, answering its metadata token
extern "C" uint32_t ncn_find_method(uint64_t module_id, const char* type_name, const char* method_name)
{
    if (g_profiler_info7 == nullptr || type_name == nullptr || method_name == nullptr)
        return 0;

    IMetaDataImport* import = nullptr;
    const HRESULT import_hr = g_profiler_info7->GetModuleMetaData(
        static_cast<ModuleID>(module_id), ofRead, IidMetaDataImport, reinterpret_cast<IUnknown**>(&import));
    if (import_hr != S_OK || import == nullptr)
        return 0;

    const WideString wide_type = ToWide(type_name);
    const WideString wide_method = ToWide(method_name);

    uint32_t found = 0;
    mdTypeDef type_def = mdTypeDefNil;
    if (import->FindTypeDefByName(wide_type.c_str(), mdTokenNil, &type_def) == S_OK)
    {
        HCORENUM enumerator = nullptr;
        mdMethodDef methods[32] = {};
        ULONG fetched = 0;
        while (found == 0 && import->EnumMethods(&enumerator, type_def, methods, 32, &fetched) == S_OK && fetched > 0)
        {
            for (ULONG i = 0; i < fetched && found == 0; ++i)
            {
                WCHAR name[256] = {};
                ULONG name_length = 0;
                if (import->GetMethodProps(methods[i], nullptr, name, 256, &name_length, nullptr, nullptr, nullptr,
                                           nullptr, nullptr) == S_OK &&
                    wide_method == name)
                {
                    found = methods[i];
                }
            }
        }
        import->CloseEnum(enumerator);
    }

    import->Release();
    return found;
}

//ncn_request_rejit asks the runtime to recompile a method the next time it is called
//That is when it asks back for the replacement body, through GetReJITParameters
extern "C" int32_t ncn_request_rejit(uint64_t module_id, uint32_t method_def)
{
    if (g_profiler_info7 == nullptr || method_def == 0)
        return -1;

    ModuleID modules[1] = {static_cast<ModuleID>(module_id)};
    mdMethodDef tokens[1] = {static_cast<mdMethodDef>(method_def)};
    return g_profiler_info7->RequestReJIT(1, modules, tokens) == S_OK ? 0 : -1;
}

//ncn_set_il_function_body hands the replacement body over at the moment the runtime asks for it
extern "C" int32_t ncn_set_il_function_body(void* function_control, const uint8_t* body, uint32_t size)
{
    if (function_control == nullptr || body == nullptr || size == 0)
        return -1;

    auto* control = static_cast<ICorProfilerFunctionControl*>(function_control);
    return control->SetILFunctionBody(size, body) == S_OK ? 0 : -1;
}

//ncn_get_il_function_body copies a method's current IL out so the Rust side can parse it
extern "C" int32_t ncn_get_il_function_body(uint64_t module_id, uint32_t method_def, uint8_t* buffer, uint32_t capacity)
{
    if (g_profiler_info7 == nullptr || buffer == nullptr || capacity == 0)
        return -1;

    LPCBYTE body = nullptr;
    ULONG size = 0;
    const HRESULT hr = g_profiler_info7->GetILFunctionBody(static_cast<ModuleID>(module_id),
                                                           static_cast<mdMethodDef>(method_def), &body, &size);
    if (hr != S_OK || body == nullptr || size == 0 || size > capacity)
        return -1;

    memcpy(buffer, body, size);
    return static_cast<int32_t>(size);
}

//ncn_initialize_current_thread lets the runtime recognize a thread belonging to this layer
//A call into the profiling API from any other thread has to be preceded by it or it fails
extern "C" int32_t ncn_initialize_current_thread()
{
    if (g_profiler_info7 == nullptr)
        return -1;
    return g_profiler_info7->InitializeCurrentThread() == S_OK ? 0 : -1;
}

//FindOrCreateAssemblyRef reuses a reference the module already carries
//Adding a duplicate would leave two entries with the same name, and every token after it in the table would shift
static mdAssemblyRef FindOrCreateAssemblyRef(IMetaDataAssemblyImport* assembly_import,
                                             IMetaDataAssemblyEmit* assembly_emit, const WideString& name)
{
    if (assembly_import != nullptr)
    {
        HCORENUM enumerator = nullptr;
        mdAssemblyRef refs[32] = {};
        ULONG fetched = 0;
        while (assembly_import->EnumAssemblyRefs(&enumerator, refs, 32, &fetched) == S_OK && fetched > 0)
        {
            for (ULONG i = 0; i < fetched; ++i)
            {
                WCHAR ref_name[256] = {};
                ULONG name_length = 0;
                if (assembly_import->GetAssemblyRefProps(refs[i], nullptr, nullptr, ref_name, 256, &name_length,
                                                         nullptr, nullptr, nullptr, nullptr) == S_OK &&
                    name == ref_name)
                {
                    assembly_import->CloseEnum(enumerator);
                    return refs[i];
                }
            }
        }
        assembly_import->CloseEnum(enumerator);
    }

    if (assembly_emit == nullptr)
        return mdAssemblyRefNil;

    ASSEMBLYMETADATA metadata = {};
    mdAssemblyRef created = mdAssemblyRefNil;
    if (assembly_emit->DefineAssemblyRef(nullptr, 0, name.c_str(), &metadata, nullptr, 0, 0, &created) != S_OK)
        return mdAssemblyRefNil;
    return created;
}

//The emit side of the assembly reference table, needed only where a module's reference is created
static const IID IidMetaDataAssemblyEmit = {
    0x211EF15B, 0x5317, 0x4438, {0xB1, 0x96, 0xDE, 0xC8, 0x7B, 0x88, 0x76, 0x93}};

//ncn_ensure_type_ref makes sure a module carries a reference to a type and answers its TypeRef token
extern "C" uint32_t ncn_ensure_type_ref(uint64_t module_id, const char* assembly_name, const char* type_name)
{
    if (g_profiler_info7 == nullptr || assembly_name == nullptr || type_name == nullptr)
        return 0;

    IMetaDataAssemblyImport* assembly_import = nullptr;
    IMetaDataAssemblyEmit* assembly_emit = nullptr;
    g_profiler_info7->GetModuleMetaData(static_cast<ModuleID>(module_id), ofRead, IidMetaDataAssemblyImport,
                                        reinterpret_cast<IUnknown**>(&assembly_import));
    g_profiler_info7->GetModuleMetaData(static_cast<ModuleID>(module_id), ofRead | ofWrite, IidMetaDataAssemblyEmit,
                                        reinterpret_cast<IUnknown**>(&assembly_emit));

    const mdAssemblyRef scope = FindOrCreateAssemblyRef(assembly_import, assembly_emit, ToWide(assembly_name));

    if (assembly_emit != nullptr)
        assembly_emit->Release();
    if (assembly_import != nullptr)
        assembly_import->Release();

    if (scope == mdAssemblyRefNil)
        return 0;

    //The scope has to be settled before the lookup: FindTypeRef only matches references without a scope when it is
    //handed mdTokenNil, and everything built here hangs off an AssemblyRef. A nil scope would therefore never find
    //the reference already made, would try to build it a second time, fail, and leave the caller without a token
    IMetaDataImport* import = nullptr;
    IMetaDataEmit* emit = nullptr;
    g_profiler_info7->GetModuleMetaData(static_cast<ModuleID>(module_id), ofRead, IidMetaDataImport,
                                        reinterpret_cast<IUnknown**>(&import));
    g_profiler_info7->GetModuleMetaData(static_cast<ModuleID>(module_id), ofRead | ofWrite, IidMetaDataEmit,
                                        reinterpret_cast<IUnknown**>(&emit));

    const WideString wide = ToWide(type_name);

    if (import != nullptr)
    {
        mdTypeRef existing = mdTypeRefNil;
        if (import->FindTypeRef(scope, wide.c_str(), &existing) == S_OK)
        {
            import->Release();
            if (emit != nullptr)
                emit->Release();
            return static_cast<uint32_t>(existing);
        }
    }

    uint32_t created = 0;
    if (emit != nullptr)
    {
        mdTypeRef type_ref = mdTypeRefNil;
        if (emit->DefineTypeRefByName(scope, wide.c_str(), &type_ref) == S_OK)
            created = static_cast<uint32_t>(type_ref);
    }

    if (import != nullptr)
        import->Release();
    if (emit != nullptr)
        emit->Release();
    return created;
}

//ncn_ensure_member_ref makes sure a module carries a reference to a member and answers its MemberRef token
//The MemberRef table holds method and field references alike; what the signature blob starts with decides which one
//this is, so a field travels through here too with a FIELD-tagged signature
extern "C" uint32_t ncn_ensure_member_ref(uint64_t module_id, const char* assembly_name, const char* type_name,
                               const char* member_name, const uint8_t* signature, uint32_t signature_size)
{
    if (g_profiler_info7 == nullptr || assembly_name == nullptr || type_name == nullptr || member_name == nullptr ||
        signature == nullptr || signature_size == 0)
        return 0;

    const uint32_t type_ref = ncn_ensure_type_ref(module_id, assembly_name, type_name);
    if (type_ref == 0)
        return 0;

    IMetaDataImport* import = nullptr;
    IMetaDataEmit* emit = nullptr;
    g_profiler_info7->GetModuleMetaData(static_cast<ModuleID>(module_id), ofRead, IidMetaDataImport,
                                        reinterpret_cast<IUnknown**>(&import));
    g_profiler_info7->GetModuleMetaData(static_cast<ModuleID>(module_id), ofRead | ofWrite, IidMetaDataEmit,
                                        reinterpret_cast<IUnknown**>(&emit));

    const WideString wide = ToWide(member_name);

    if (import != nullptr)
    {
        mdMemberRef existing = mdMemberRefNil;
        if (import->FindMemberRef(static_cast<mdTypeRef>(type_ref), wide.c_str(), signature, signature_size,
                                  &existing) == S_OK)
        {
            import->Release();
            if (emit != nullptr)
                emit->Release();
            return static_cast<uint32_t>(existing);
        }
    }

    uint32_t created = 0;
    if (emit != nullptr)
    {
        mdMemberRef member_ref = mdMemberRefNil;
        if (emit->DefineMemberRef(static_cast<mdTypeRef>(type_ref), wide.c_str(), signature, signature_size,
                                  &member_ref) == S_OK)
            created = static_cast<uint32_t>(member_ref);
    }

    if (import != nullptr)
        import->Release();
    if (emit != nullptr)
        emit->Release();
    return created;
}

//ncn_define_user_string interns a string literal and answers its token
//Strings live in a heap of their own, which is why they need an entry point of their own
//The caller hands over UTF-16 code units, the same shape the heap stores
extern "C" uint32_t ncn_define_user_string(uint64_t module_id, const uint16_t* text, uint32_t length)
{
    if (g_profiler_info7 == nullptr || text == nullptr)
        return 0;

    IMetaDataEmit* emit = nullptr;
    if (FAILED(g_profiler_info7->GetModuleMetaData(static_cast<ModuleID>(module_id), ofRead | ofWrite,
                                                   IidMetaDataEmit, reinterpret_cast<IUnknown**>(&emit))) ||
        emit == nullptr)
        return 0;

    mdString token = 0;
    const HRESULT hr = emit->DefineUserString(reinterpret_cast<LPCWSTR>(text), length, &token);
    emit->Release();
    return SUCCEEDED(hr) ? static_cast<uint32_t>(token) : 0;
}

//The layer stays in the process for its whole life, so it never reports itself as unloadable
extern "C" int32_t ncn_com_can_unload_now()
{
    return S_FALSE;
}
