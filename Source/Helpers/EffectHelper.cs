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

        if (Everest.Content.TryGet<AssetTypeXml>(path, out ModAsset asset))
        {
            string directory = Path.GetDirectoryName(path);

            XmlDocument xml = new();
            xml.Load(asset.Stream);
            atlas.LoadXmlData(xml, directory);
            
            return atlas;
        }
        
        Logger.Warn(LogID, $"Failed to find atlas data file at {path}!");
        return null;
    }

    private static void LoadXmlData(this Atlas atlas, XmlDocument xml, string directory)
    {
        foreach (XmlElement tex in xml["atlas"])
        {
            string sourcePath = Path.Combine(directory, tex.GetAttribute("n")).Replace('\\', '/');
            if (!Everest.Content.TryGet(sourcePath, out ModAsset asset))
            {
                Logger.Warn(LogID, $"Failed to find atlas source image at {sourcePath}, skipping!");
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
        public int CurrentSlot { get; private set; }

        public ResetGraphicsDeviceOnDispose(GraphicsDevice graphicsDevice, int startingSlot = 0)
        {
            this.graphicsDevice = graphicsDevice;
            
            previousBlendState = this.graphicsDevice.BlendState;
            previousDepthStencilState = this.graphicsDevice.DepthStencilState;
            previousRasterizerState = this.graphicsDevice.RasterizerState;

            CurrentSlot = startingSlot;
        }

        public int AddSlot(int slot)
        {
            if (!registeredSlots.Add(CurrentSlot = slot))
                throw new InvalidOperationException("Cannot register the same slot multiple times!");

            previousTextures.Add(graphicsDevice.Textures[CurrentSlot]);
            previousSamplerStates.Add(graphicsDevice.SamplerStates[CurrentSlot]);

            return CurrentSlot;
        }
        public void AddSlots(params IEnumerable<int> slots)
        {
            foreach (int slot in slots)
                AddSlot(slot);
        }

        public int NextSlot()
            => AddSlot(CurrentSlot++);

        public void Dispose()
        {
            // no idea if this is in any way correct
            ObjectDisposedException.ThrowIf(previousTextures is null, this);
            ObjectDisposedException.ThrowIf(previousSamplerStates is null, this);
            ObjectDisposedException.ThrowIf(previousBlendState is null, this);
            ObjectDisposedException.ThrowIf(previousDepthStencilState is null, this);
            ObjectDisposedException.ThrowIf(previousRasterizerState is null, this);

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

            GC.SuppressFinalize(this);
        }
    }
}
