public class ResolutionData
{
    public readonly int Width;
    public readonly int Height;

    public ResolutionData(int width, int height)
    {
        Width = width;
        Height = height;
    }

    public override string ToString() => $"{Width} x {Height}";
}
