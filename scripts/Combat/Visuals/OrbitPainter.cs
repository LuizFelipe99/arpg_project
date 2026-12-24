using Godot;

namespace ArpgBase.Combat.Visuals;

public sealed class OrbitPainter(OrbitStyle style) : IEffectPainter
{
    public void Paint(CanvasItem canvas, EffectMoment moment)
    {
        AreaBase.Paint(canvas, moment, 0.45f);
        var orbitRadius = AreaBase.FindRadius(moment) * 0.8f;
        for (var pieceIndex = 0; pieceIndex < style.Count; pieceIndex++)
        {
            var orbitAngle = Mathf.Tau * pieceIndex / style.Count + style.FindTurn(moment);
            SoftMeshes.DrawRibbon(canvas, orbitRadius * 1.15f, orbitAngle, new Color(moment.Palette.Core, 0.16f));
            var bob = Mathf.Sin(moment.ElapsedSeconds * 2.4f + pieceIndex) * 3f;
            var position = Vector2.FromAngle(orbitAngle) * (orbitRadius + bob);
            moment.Place(canvas, position, style.IsUpright ? 0f : orbitAngle + Mathf.Pi / 2f, style.Scale);
            style.PaintPiece(canvas);
            moment.Release(canvas);
        }
    }
}
