using ArpgBase.Skills;

namespace ArpgBase.Combat.Spells;

public sealed record MinionOrders(SkillCast Cast, MinionSquad Squad, IMinionAttack Attack);
