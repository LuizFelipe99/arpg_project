using ArpgBase.Combat;
using Godot;

namespace ArpgBase.Enemies;

public readonly record struct EnemyReplicaState(Vector2 Position, float Health, int AttackCount, StatusMask Statuses);
