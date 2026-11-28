using System.Collections.Generic;

public class ShadeGroup : IRoomShade
{
    private readonly List<IRoomShade> shades;

    public ShadeGroup(List<IRoomShade> shades)
    {
        this.shades = shades;
    }

    public void SetLit(bool lit, bool instant)
    {
        foreach (IRoomShade shade in shades)
        {
            shade.SetLit(lit, instant);
        }
    }
}
