using AmigaNet.Amos.Screens;
using AmigaNet.Types.Graphics;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Kompania.Android;

internal sealed class LegionRenderer(GraphicsDevice graphics) : IDisposable
{
    private readonly SpriteBatch batch = new(graphics);
    private readonly RenderTarget2D surface = new(graphics, 640, 520, false,
        SurfaceFormat.Color, DepthFormat.None);
    private readonly Dictionary<object, Texture2D> textures = [];
    private readonly HashSet<object> used = [];

    public RenderTarget2D Render(IScreensManager manager)
    {
        used.Clear();
        graphics.SetRenderTarget(surface);
        graphics.Clear(Color.Black);
        foreach (var screen in manager.Screens)
        {
            if (!screen.IsVisible) continue;
            var scale = screen.PixelMode < PixelMode.Hires ? 2 : 1;
            batch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp,
                transformMatrix: Matrix.CreateScale(scale));
            var x = screen.X - manager.Display.X;
            var y = screen.Y - manager.Display.Y;
            var clip = new Rectangle(x, y, screen.DisplayWidth, screen.DisplayHeight);
            DrawClipped(GetTexture(screen, screen.Data, screen.Width, screen.Height, false, screen.IsModified),
                new Rectangle(x - screen.OffsetX, y - screen.OffsetY, screen.Width, screen.Height), clip);
            screen.IsModified = false;

            if (manager.ShouldUpdateBobs || manager.AutoUpdateBobs)
            {
                foreach (var bob in screen.Bobs.OrderBy(b => b.Y))
                {
                    var image = bob.Data;
                    DrawClipped(GetTexture(bob, image, bob.IsModified),
                        new Rectangle(x + bob.X - image.HotspotX - screen.OffsetX,
                            y + bob.Y - image.HotspotY - screen.OffsetY, image.Width, image.Height), clip);
                    bob.IsModified = false;
                }
            }
            if (screen.CurrentShape is { } shape)
                DrawClipped(GetTexture(shape, shape.Data, shape.Width, shape.Height, false, true),
                    new Rectangle(x + shape.X - screen.OffsetX, y + shape.Y - screen.OffsetY,
                        shape.Width, shape.Height), clip);
            batch.End();
        }

        batch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp,
            transformMatrix: Matrix.CreateScale(2));
        foreach (var sprite in manager.Display.Sprites)
        {
            if (sprite is null) continue;
            var image = sprite.Data;
            batch.Draw(GetTexture(sprite, image, sprite.IsModified),
                new Vector2(sprite.X - manager.Display.X, sprite.Y - manager.Display.Y), Color.White);
            sprite.IsModified = false;
        }
        batch.End();
        graphics.SetRenderTarget(null);
        foreach (var key in textures.Keys.Where(key => !used.Contains(key)).ToArray())
        {
            textures[key].Dispose();
            textures.Remove(key);
        }
        return surface;
    }

    private void DrawClipped(Texture2D texture, Rectangle destination, Rectangle clip)
    {
        var visible = Rectangle.Intersect(destination, clip);
        if (visible.Width <= 0 || visible.Height <= 0) return;
        batch.Draw(texture, visible,
            new Rectangle(visible.X - destination.X, visible.Y - destination.Y,
                visible.Width, visible.Height), Color.White);
    }

    private Texture2D GetTexture(object key, ImageData image, bool dirty) =>
        GetTexture(key, image.Pixels, image.Width, image.Height, image.UseMask, dirty);

    private Texture2D GetTexture(object key, Pixel[] pixels, int width, int height, bool mask, bool dirty)
    {
        used.Add(key);
        var exists = textures.TryGetValue(key, out var texture);
        if (exists && (texture!.Width != width || texture.Height != height))
        {
            texture.Dispose();
            exists = false;
        }
        if (!exists)
            textures[key] = texture = new Texture2D(graphics, width, height);
        if (!exists || dirty)
        {
            var colors = new Color[width * height];
            for (var i = 0; i < colors.Length; i++)
            {
                var pixel = pixels[i];
                if (pixel is not null && (!mask || pixel.Index > 0))
                    colors[i] = new Color(pixel.R, pixel.G, pixel.B);
            }
            texture!.SetData(colors);
        }
        return texture!;
    }

    public void Dispose()
    {
        foreach (var texture in textures.Values) texture.Dispose();
        surface.Dispose();
        batch.Dispose();
    }
}
