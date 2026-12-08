using NacreCraft.Registry;

namespace NacreCraft.Client.Render.Model;

//ResolvableModel an unbaked model that can declare its dependencies before baking, maps to vanilla
//net.minecraft.client.resources.model.ResolvableModel
public interface ResolvableModel
{
    void ResolveDependencies(Resolver resolver);

    //Resolver receives every model id an unbaked model references
    public interface Resolver
    {
        void MarkDependency(Identifier location);
    }
}
