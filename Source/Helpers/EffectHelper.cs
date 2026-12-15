using System.IO;
using System.Xml;

namespace Celeste.Mod.aonHelper.Helpers;

public static class EffectHelper
{
    private const string LogID = $"{nameof(aonHelper)}/{nameof(EffectHelper)}";
    
    public static Effect LoadEffect(string id)
    {
        string path = $"aonHelper:/Effects/aonHelper/{id}.cso";

        if (Everest.Content.TryGet(path, out ModAsset effect))
        {
            Logger.Info(LogID, $"Loaded effect from path '{path}'.");
            return new Effect(Engine.Graphics.GraphicsDevice, effect.Data);
        }

        Logger.Warn(LogID, $"Failed to find effect at path '{path}'!");
        return null;
    }

    public static void DisposeAndSetNull(ref Effect effect)
    {
        effect?.Dispose();
        effect = null;
    }

    public static Atlas LoadAtlas(string path)
    {
        Atlas atlas = new() { Sources = [] };

        if (!Everest.Content.TryGet<AssetTypeXml>(path, out ModAsset asset))
        {
            Logger.Warn(LogID, $"Failed to find atlas data file at '{path}'!");
            return null;
        }

        string directory = Path.GetDirectoryName(path);

        XmlDocument xml = new();
        xml.Load(asset.Stream);
        LoadXmlDataFor(atlas, xml, directory);
            
        return atlas;
    }

    private static void LoadXmlDataFor(Atlas atlas, XmlDocument xml, string directory)
    {
        foreach (XmlElement tex in xml["atlas"])
        {
            // todo: is this correct?
            string sourcePath = Path.Combine(directory, tex.GetAttribute("n")).Replace('\\', '/');
            if (!Everest.Content.TryGet(sourcePath, out ModAsset asset))
            {
                Logger.Warn(LogID, $"Failed to find atlas source image at '{sourcePath}', skipping!");
                continue;
            }
        
            VirtualTexture virtualTexture = VirtualContent.CreateTexture(asset);
            MTexture source = new(virtualTexture) { Atlas = atlas };
            atlas.Sources.Add(virtualTexture);

            foreach (XmlElement img in tex)
            {
                string name = img.Attr("n");
            
                int x = img.AttrInt("x");
                int y = img.AttrInt("y");
                int w = img.AttrInt("w");
                int h = img.AttrInt("h");
                Rectangle rect = new(x, y, w, h);

                if (img.HasAttr("fx"))
                {
                    int fx = img.AttrInt("fx");
                    int fy = img.AttrInt("fy");
                    int fw = img.AttrInt("fw");
                    int fh = img.AttrInt("fh");
                    atlas.Textures[name] = new MTexture(source, name, rect, new Vector2(-fx, -fy), fw, fh);
                }
                else
                    atlas.Textures[name] = new MTexture(source, name, rect);
            }
        }
    }

    public class ResetGraphicsDeviceOnDispose : IDisposable
    {
        private readonly GraphicsDevice graphicsDevice;

        private List<Texture> previousTextures = [];
        private List<SamplerState> previousSamplerStates = [];

        private BlendState previousBlendState;
        private DepthStencilState previousDepthStencilState;
        private RasterizerState previousRasterizerState;

        private readonly HashSet<int> registeredSlots = [];
        public int[] RegisteredSlots => registeredSlots.ToArray();

        private readonly int startingSlot;
        public int CurrentSlot { get; private set; }

        private bool disposed;

        public ResetGraphicsDeviceOnDispose(GraphicsDevice graphicsDevice, int startingSlot = 0)
        {
            this.graphicsDevice = graphicsDevice;
            
            previousBlendState = this.graphicsDevice.BlendState;
            previousDepthStencilState = this.graphicsDevice.DepthStencilState;
            previousRasterizerState = this.graphicsDevice.RasterizerState;

            this.startingSlot = startingSlot;
            CurrentSlot = -1;
        }

        public int TrackSlot(int slot)
        {
            if (slot < 0)
                throw new IndexOutOfRangeException("Cannot register a negative slot!");
            if (!registeredSlots.Add(slot))
                throw new InvalidOperationException("Cannot register the same slot multiple times!");

            previousTextures.Add(graphicsDevice.Textures[slot]);
            previousSamplerStates.Add(graphicsDevice.SamplerStates[slot]);

            CurrentSlot = slot;
            return CurrentSlot;
        }
        public void TrackSlots(params IEnumerable<int> slots)
        {
            foreach (int slot in slots)
                TrackSlot(slot);
        }

        public int TrackNextSlot()
            => TrackSlot(CurrentSlot == -1 ? startingSlot : CurrentSlot + 1);

        public void Dispose()
        {
            // no idea if this is in any way correct
            if (disposed)
                return;

            foreach ((int i, Texture texture, SamplerState samplerState) in RegisteredSlots.Zip(previousTextures, previousSamplerStates))
            {
                graphicsDevice.Textures[i] = texture;
                graphicsDevice.SamplerStates[i] = samplerState;
            }

            graphicsDevice.BlendState = previousBlendState;
            graphicsDevice.DepthStencilState = previousDepthStencilState;
            graphicsDevice.RasterizerState = previousRasterizerState;

            previousTextures = null;
            previousSamplerStates = null;
            previousBlendState = null;
            previousDepthStencilState = null;
            previousRasterizerState = null;

            disposed = true;
            GC.SuppressFinalize(this);
        }
    }
}
