using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace DynamicIsland.Services;

/// <summary>Color dominante de una portada, apto para dibujar sobre negro.</summary>
public static class ArtworkColor
{
    private const int SampleSize = 16;
    private const int NearBlack = 30;
    private const int NearWhite = 225;
    private const double MinLuminance = 0.45;

    /// <summary>Blanco si la portada no tiene ningún color aprovechable.</summary>
    public static Color GetDominant(BitmapSource image)
    {
        var reduced = new TransformedBitmap(image, new ScaleTransform(
            (double)SampleSize / image.PixelWidth,
            (double)SampleSize / image.PixelHeight));
        var bitmap = new FormatConvertedBitmap(reduced, PixelFormats.Bgra32, null, 0);

        int stride = bitmap.PixelWidth * 4;
        byte[] pixels = new byte[stride * bitmap.PixelHeight];
        bitmap.CopyPixels(pixels, stride, 0);

        double red = 0, green = 0, blue = 0;
        int count = 0;

        for (int i = 0; i < pixels.Length; i += 4)
        {
            byte b = pixels[i], g = pixels[i + 1], r = pixels[i + 2], alpha = pixels[i + 3];

            bool isTransparent = alpha < 128;
            bool isNearBlack = Math.Max(r, Math.Max(g, b)) < NearBlack;
            bool isNearWhite = Math.Min(r, Math.Min(g, b)) > NearWhite;

            if (isTransparent || isNearBlack || isNearWhite)
                continue;

            red += r;
            green += g;
            blue += b;
            count++;
        }

        return count == 0 ? Colors.White : Lighten(red / count, green / count, blue / count);
    }

    private static Color Lighten(double red, double green, double blue)
    {
        double luminance = Luminance(red, green, blue);

        if (luminance < MinLuminance)
        {
            // Primero sube el brillo, que conserva el tono.
            double max = Math.Max(red, Math.Max(green, blue));
            double gain = Math.Min(MinLuminance / luminance, 255 / max);
            red *= gain;
            green *= gain;
            blue *= gain;

            // Si no alcanza (los azules, por ejemplo), mezcla con blanco lo que falte.
            luminance = Luminance(red, green, blue);
            double white = Math.Max(0, (MinLuminance - luminance) / (1 - luminance));
            red += (255 - red) * white;
            green += (255 - green) * white;
            blue += (255 - blue) * white;
        }

        return Color.FromRgb((byte)Math.Round(red), (byte)Math.Round(green), (byte)Math.Round(blue));
    }

    private static double Luminance(double red, double green, double blue) =>
        (0.2126 * red + 0.7152 * green + 0.0722 * blue) / 255;
}
