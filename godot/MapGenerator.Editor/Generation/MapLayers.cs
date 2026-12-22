using System;
using System.Threading;

namespace MapGenerator.Editor.Generation;

internal sealed record MapLayers(MapFrame Frame, byte[] Altitude, byte[] Regions)
{
    internal static MapLayers Create(MapFrame frame, uint[] palette, CancellationToken token)
    {
        int count = checked(frame.Request.Side * frame.Request.Side);
        if (frame.Heights.Length != count || frame.Regions.Length != count || frame.Colors.Length != checked(count * 3))
            throw new ArgumentException("Dimensions incompatibles pour les couches de la carte.");
        if (frame.Downstream != null && frame.Downstream.Length != count)
            throw new ArgumentException("Dimensions incompatibles pour les directions aval.");
        if ((frame.Discharge != null && frame.Discharge.Length != count) || (frame.Sources != null && frame.Sources.Length != count))
            throw new ArgumentException("Dimensions incompatibles pour les apports.");
        if (frame.ChannelWidths != null && frame.ChannelWidths.Length != count)
            throw new ArgumentException("Dimensions incompatibles pour les lits.");
        if (frame.Currents != null && frame.Currents.Length != count)
            throw new ArgumentException("Dimensions incompatibles pour les courants.");
        if (frame.Climate != null && frame.Climate.Length != count)
            throw new ArgumentException("Dimensions incompatibles pour le climat.");
        if (frame.Entities is { } entities)
        {
            if (entities.Colors.Length != frame.Colors.Length)
                throw new ArgumentException("Dimensions incompatibles pour les entités.");
            if (entities.HouseAnchors.Length > entities.Count || Array.Exists(entities.HouseAnchors, i => (uint)i >= count))
                throw new ArgumentException("Liste des ancres de maison invalide.");
        }
        if (frame.Network != null && frame.Network.Colors.Length != frame.Colors.Length)
            throw new ArgumentException("Dimensions incompatibles pour le réseau.");
        if (frame.Views is { } views)
        {
            int length = frame.Colors.Length;
            if (views.Biomes.Length != length)
                throw new ArgumentException("Dimensions incompatibles pour les biomes.");
            if (frame.Climate == null || views.Temperature.Length != length || views.Humidity.Length != length || views.Forest.Length != length)
                throw new ArgumentException("Dimensions incompatibles pour les vues du climat.");
        }
        var altitude = new byte[frame.Colors.Length];
        var regions = new byte[frame.Colors.Length];
        int floor = frame.Request.MinimumMeters;
        int range = frame.Request.MaximumMeters - floor;
        for (int i = 0; i < count; i++)
        {
            if (i % frame.Request.Side == 0)
                token.ThrowIfCancellationRequested();
            byte level = (byte)Math.Clamp((frame.Heights[i] - floor) * 255 / range, 0, 255);
            int index = 3 * i;
            altitude[index] = altitude[index + 1] = altitude[index + 2] = level;
            int id = frame.Regions[i];
            if ((uint)id >= palette.Length)
                throw new ArgumentException($"Région inconnue à la tuile {i}.");
            uint color = palette[id];
            regions[index] = (byte)(color >> 24);
            regions[index + 1] = (byte)(color >> 16);
            regions[index + 2] = (byte)(color >> 8);
        }
        return new(frame, altitude, regions);
    }
}
