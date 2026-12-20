using System.Text.Json;
using NacreCraft.Client.Model.Geom;
using NacreCraft.Registry;

namespace NacreCraft.Client.Model;

//ModelDump serializes NC's baked entity model layers using the same JSON schema as NcTestMod's ModelDump
//Enabled with NC_DUMP_MODELS=<output path or 1>; NC_DUMP_MODELS_ONLY=1 exits right after writing the dump
public static class ModelDump
{
    private const string DefaultPath = "ncdump/nc-models.json";

    //TryGetRequestedPath returns true when model dumping was requested and resolves the output path
    public static bool TryGetRequestedPath(out string path)
    {
        var value = Environment.GetEnvironmentVariable("NC_DUMP_MODELS");
        if (string.IsNullOrEmpty(value))
        {
            path = string.Empty;
            return false;
        }
        path = value is "1" or "true" ? DefaultPath : value;
        return true;
    }

    public static void Write(string outputPath)
    {
        if (Path.GetDirectoryName(Path.GetFullPath(outputPath)) is { Length: > 0 } directory)
            Directory.CreateDirectory(directory);
        using var stream = File.Create(outputPath);
        using var writer = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true });
        writer.WriteStartObject();
        writer.WriteStartObject("layers");
        WriteLayer(writer, ModelLayers.Player, new PlayerModel().Root, 64f, 64f);
        WriteLayer(writer, ModelLayers.Zombie, new HumanoidModel().Root, 64f, 64f);
        WriteLayer(writer, ModelLayers.ZombieBaby, new BabyZombieModel().Root, 64f, 64f);
        WriteLayer(writer, ModelLayers.Drowned, new DrownedModel().Root, 64f, 64f);
        WriteLayer(writer, ModelLayers.DrownedOuter, new DrownedModel(0.25f).Root, 64f, 64f);
        WriteLayer(writer, ModelLayers.DrownedBaby, new BabyZombieModel().Root, 64f, 64f);
        WriteLayer(writer, ModelLayers.DrownedBabyOuter, new BabyZombieModel(0.25f).Root, 64f, 64f);
        WriteLayer(writer, ModelLayers.ZombieVillager, new ZombieVillagerModel().Root, 64f, 64f);
        WriteLayer(writer, ModelLayers.ZombieVillagerBaby, new BabyZombieVillagerModel().Root, 64f, 64f);
        WriteLayer(writer, ModelLayers.ZombifiedPiglin, new ZombifiedPiglinModel().Root, 64f, 64f);
        WriteLayer(writer, ModelLayers.ZombifiedPiglinBaby, new BabyZombifiedPiglinModel().Root, 64f, 64f);
        WriteLayer(writer, ModelLayers.Skeleton, new SkeletonModel().Root, 64f, 32f);
        WriteLayer(writer, ModelLayers.Stray, new SkeletonModel().Root, 64f, 32f);
        WriteLayer(writer, ModelLayers.StrayOuter,
            new SkeletonModel(HumanoidOuterModel.CreateRoot(false, 64f, 32f)).Root, 64f, 32f);
        WriteLayer(writer, ModelLayers.Creeper, new CreeperModel().Root, 64f, 32f);
        WriteLayer(writer, ModelLayers.Cow, new CowModel().Root, 64f, 64f);
        WriteLayer(writer, ModelLayers.CowBaby, new BabyCowModel().Root, 64f, 64f);
        WriteLayer(writer, ModelLayers.ColdCow, new ColdCowModel().Root, 64f, 64f);
        WriteLayer(writer, ModelLayers.WarmCow, new WarmCowModel().Root, 64f, 64f);
        WriteLayer(writer, ModelLayers.Mooshroom, new CowModel().Root, 64f, 64f);
        WriteLayer(writer, ModelLayers.Pig, new PigModel().Root, 64f, 64f);
        WriteLayer(writer, ModelLayers.PigBaby, new BabyPigModel().Root, 32f, 32f);
        WriteLayer(writer, ModelLayers.ColdPig, new ColdPigModel().Root, 64f, 64f);
        WriteLayer(writer, ModelLayers.Sheep, new SheepModel().Root, 64f, 32f);
        WriteLayer(writer, ModelLayers.SheepBaby, new BabySheepModel().Root, 64f, 32f);
        WriteLayer(writer, ModelLayers.SheepWool, new SheepWoolModel().Root, 64f, 32f);
        WriteLayer(writer, ModelLayers.SheepBabyWool, new BabySheepModel().Root, 64f, 32f);
        WriteLayer(writer, ModelLayers.Chicken, new ChickenModel().Root, 64f, 32f);
        WriteLayer(writer, ModelLayers.ChickenBaby, new BabyChickenModel().Root, 16f, 16f);
        WriteLayer(writer, ModelLayers.ColdChicken, new ColdChickenModel().Root, 64f, 32f);
        WriteLayer(writer, ModelLayers.Spider, new SpiderModel().Root, 64f, 32f);
        WriteLayer(writer, ModelLayers.ArmorStand, ArmorStandModel.CreateRoot(), 64f, 64f);
        WriteLayer(writer, ModelLayers.LeashKnot, new LeashKnotModel().Root, 32f, 32f);
        WriteLayer(writer, ModelLayers.Arrow, new ArrowModel().Root, 32f, 32f);
        WriteLayer(writer, ModelLayers.Minecart, new MinecartModel().Root, 64f, 32f);
        WriteLayer(writer, ModelLayers.Slime, new SlimeModel().Root, 64f, 32f);
        WriteLayer(writer, ModelLayers.SlimeOuter, new SlimeOuterModel().Root, 64f, 32f);
        WriteLayer(writer, ModelLayers.Villager, new VillagerModel().Root, 64f, 64f);
        WriteLayer(writer, ModelLayers.VillagerBaby, new BabyVillagerModel().Root, 64f, 64f);
        WriteLayer(writer, ModelLayers.Silverfish, new SilverfishModel().Root, 64f, 32f);
        WriteLayer(writer, ModelLayers.Squid, new SquidModel().Root, 64f, 32f);
        WriteLayer(writer, ModelLayers.SquidBaby, new BabySquidModel().Root, 32f, 32f);
        WriteLayer(writer, ModelLayers.PolarBearBaby, new BabyPolarBearModel().Root, 64f, 64f);
        WriteLayer(writer, ModelLayers.Endermite, new EndermiteModel().Root, 64f, 32f);
        WriteLayer(writer, ModelLayers.Bogged, new BoggedModel().Root, 64f, 32f);
        WriteLayer(writer, ModelLayers.Parched, new ParchedModel().Root, 64f, 64f);
        writer.WriteEndObject();
        writer.WriteEndObject();
        writer.Flush();
    }

    private static void WriteLayer(Utf8JsonWriter writer, ModelLayerLocation location, ModelPart root,
        float textureWidth, float textureHeight)
    {
        writer.WriteStartObject(location.ToString());
        writer.WriteNumber("textureWidth", textureWidth);
        writer.WriteNumber("textureHeight", textureHeight);
        writer.WritePropertyName("root");
        WritePart(writer, root);
        writer.WriteEndObject();
    }

    private static void WritePart(Utf8JsonWriter writer, ModelPart part)
    {
        writer.WriteStartObject();
        writer.WriteStartArray("pose");
        writer.WriteNumberValue(part.X);
        writer.WriteNumberValue(part.Y);
        writer.WriteNumberValue(part.Z);
        writer.WriteNumberValue(part.XRot);
        writer.WriteNumberValue(part.YRot);
        writer.WriteNumberValue(part.ZRot);
        writer.WriteNumberValue(part.XScale);
        writer.WriteNumberValue(part.YScale);
        writer.WriteNumberValue(part.ZScale);
        writer.WriteEndArray();
        writer.WriteBoolean("visible", part.Visible);
        writer.WriteBoolean("skipDraw", part.SkipDraw);

        writer.WriteStartArray("cubes");
        foreach (var cube in part.Cubes)
        {
            writer.WriteStartObject();
            writer.WriteNumber("minX", cube.MinX);
            writer.WriteNumber("minY", cube.MinY);
            writer.WriteNumber("minZ", cube.MinZ);
            writer.WriteNumber("maxX", cube.MaxX);
            writer.WriteNumber("maxY", cube.MaxY);
            writer.WriteNumber("maxZ", cube.MaxZ);
            writer.WriteStartArray("polygons");
            foreach (var polygon in cube.Polygons)
            {
                writer.WriteStartObject();
                writer.WriteStartArray("normal");
                writer.WriteNumberValue(polygon.Normal.X);
                writer.WriteNumberValue(polygon.Normal.Y);
                writer.WriteNumberValue(polygon.Normal.Z);
                writer.WriteEndArray();
                writer.WriteStartArray("vertices");
                foreach (var vertex in polygon.Vertices)
                {
                    writer.WriteStartArray();
                    writer.WriteNumberValue(vertex.X);
                    writer.WriteNumberValue(vertex.Y);
                    writer.WriteNumberValue(vertex.Z);
                    writer.WriteNumberValue(vertex.U);
                    writer.WriteNumberValue(vertex.V);
                    writer.WriteEndArray();
                }
                writer.WriteEndArray();
                writer.WriteEndObject();
            }
            writer.WriteEndArray();
            writer.WriteEndObject();
        }
        writer.WriteEndArray();

        writer.WriteStartObject("children");
        foreach (var (name, child) in part.Children)
        {
            writer.WritePropertyName(name);
            WritePart(writer, child);
        }
        writer.WriteEndObject();
        writer.WriteEndObject();
    }
}
