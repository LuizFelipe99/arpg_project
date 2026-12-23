using Godot;

namespace ArpgBase.World;

public partial class TorchFlicker : PointLight2D
{
    private const float FlickerStrength = 0.06f;
    private const float SlowWaveSpeed = 2.1f;
    private const float FastWaveSpeed = 3.7f;
    private const float PhasePerPixel = 0.013f;

    private float _baseEnergy;
    private float _elapsedSeconds;

    public override void _Ready()
    {
        _baseEnergy = Energy;
        _elapsedSeconds = (GlobalPosition.X + GlobalPosition.Y) * PhasePerPixel;
    }

    public override void _Process(double delta)
    {
        _elapsedSeconds += (float)delta;
        var wave = (Mathf.Sin(_elapsedSeconds * SlowWaveSpeed) + Mathf.Sin(_elapsedSeconds * FastWaveSpeed)) / 2f;
        Energy = _baseEnergy * (1f + FlickerStrength * wave);
    }
}
