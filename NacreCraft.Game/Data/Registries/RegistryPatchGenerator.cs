using NacreCraft.Registry;

namespace NacreCraft.Game.Data.RegistryGen;

//RegistryPatchGenerator runs a RegistrySetBuilder against the built-in registries and validates biomes, maps to vanilla RegistryPatchGenerator
public static class RegistryPatchGenerator
{
    public static RegistrySetBuilder.PatchedRegistries CreateLookup(HolderLookupProvider vanilla, RegistrySetBuilder packBuilder)
    {
        var access = vanilla as RegistryAccess ?? BuiltInRegistries.CreateRegistryAccess();
        var patched = packBuilder.BuildPatch(access, vanilla);
        if (patched.Full is RegistryAccess full)
            VanillaRegistries.ValidateThatAllBiomeFeaturesHaveBiomeFilter(full);
        return patched;
    }
}
