using ArpgBase.Combat;

namespace ArpgBase.Audio;

public sealed class CombatSounds(SoundBoard soundBoard)
{
    private const float AudibleDamage = 0.5f;

    public void PlayAttack(ShotRequest request)
    {
        var characterClass = request.Shooter.Character.Class;
        if (characterClass.IsMelee)
        {
            soundBoard.Play(SoundIds.AttackSwing);
            return;
        }

        soundBoard.Play(characterClass.ProjectileLook == ProjectileLook.Arrow ? SoundIds.AttackBow : SoundIds.AttackMagic);
    }

    public void PlaySpell(SkillCast cast)
    {
        if (cast.Profile.IsSustained)
        {
            return;
        }

        soundBoard.Play(SoundIds.ForSpell(cast.Profile.Skill.Element));
    }

    public void PlayEnemyHit(DamageHit hit)
    {
        if (hit.IsFromAlly || hit.IsPeriodic || hit.Amount < AudibleDamage)
        {
            return;
        }

        soundBoard.Play(hit.IsCritical ? SoundIds.CriticalHit : SoundIds.Hit);
    }

    public void PlayEnemyDeath()
    {
        soundBoard.Play(SoundIds.EnemyDeath);
    }

    public void PlayPlayerHurt()
    {
        soundBoard.Play(SoundIds.PlayerHurt);
    }
}
