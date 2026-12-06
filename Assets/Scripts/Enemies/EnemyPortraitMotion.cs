using UnityEngine;

namespace Grimatch
{
    internal readonly struct EnemyPortraitMotion
    {
        private static readonly EnemyPortraitMotion Gloomling = new EnemyPortraitMotion(
            idleRate: 4.9f, sway: 2f, bob: 5f, breath: 0.04f,
            attackDuration: 0.35f, strikeAt: 0.46f, recoil: 17f,
            windup: new PortraitPose(-7f, -11f, 4f, 0.13f, -0.16f),
            strike: new PortraitPose(23f, 13f, -10f, -0.07f, 0.15f),
            collapse: new PortraitPose(-10f, -20f, 16f, 0.08f, -0.35f));

        private static readonly EnemyPortraitMotion Boneguard = new EnemyPortraitMotion(
            idleRate: 2.2f, sway: 1f, bob: 2f, breath: 0.013f,
            attackDuration: 0.44f, strikeAt: 0.51f, recoil: 10f,
            windup: new PortraitPose(-8f, -4f, 7f, 0.06f, -0.03f),
            strike: new PortraitPose(28f, -1f, -8f, 0.10f, -0.08f),
            collapse: new PortraitPose(-8f, -23f, 25f, 0.06f, -0.23f));

        private static readonly EnemyPortraitMotion CaveStalker = new EnemyPortraitMotion(
            idleRate: 5.6f, sway: 4f, bob: 2f, breath: 0.03f,
            attackDuration: 0.32f, strikeAt: 0.36f, recoil: 24f,
            windup: new PortraitPose(-8f, -12f, 5f, 0.16f, -0.18f),
            strike: new PortraitPose(37f, 19f, -14f, 0.04f, 0.12f),
            collapse: new PortraitPose(-17f, -19f, 24f, 0.02f, -0.28f));

        private static readonly EnemyPortraitMotion HexWitch = new EnemyPortraitMotion(
            idleRate: 2.6f, sway: 3f, bob: 9f, breath: 0.018f,
            attackDuration: 0.56f, strikeAt: 0.59f, recoil: 14f,
            windup: new PortraitPose(-7f, 14f, 6f, -0.06f, 0.10f),
            strike: new PortraitPose(12f, 20f, -7f, 0.08f, 0.07f),
            collapse: new PortraitPose(4f, 15f, -8f, -0.18f, 0.02f));

        private static readonly EnemyPortraitMotion RottingBrute = new EnemyPortraitMotion(
            idleRate: 1.8f, sway: 3f, bob: 3f, breath: 0.025f,
            attackDuration: 0.65f, strikeAt: 0.65f, recoil: 8f,
            windup: new PortraitPose(-8f, 16f, 9f, -0.08f, 0.13f),
            strike: new PortraitPose(30f, -12f, -9f, 0.16f, -0.17f),
            collapse: new PortraitPose(8f, -28f, -15f, 0.20f, -0.30f));

        private static readonly EnemyPortraitMotion HollowKnight = new EnemyPortraitMotion(
            idleRate: 2f, sway: 1.5f, bob: 3f, breath: 0.018f,
            attackDuration: 0.59f, strikeAt: 0.54f, recoil: 12f,
            windup: new PortraitPose(-14f, 9f, 11f, -0.05f, 0.09f),
            strike: new PortraitPose(34f, -4f, -13f, 0.12f, -0.06f),
            collapse: new PortraitPose(-13f, -24f, 15f, -0.06f, -0.26f));

        private readonly float idleRate;
        private readonly float sway;
        private readonly float bob;
        private readonly float breath;
        private readonly float strikeAt;
        private readonly float recoil;
        private readonly PortraitPose windup;
        private readonly PortraitPose strike;
        private readonly PortraitPose collapse;

        public float AttackDuration { get; }

        private EnemyPortraitMotion(
            float idleRate, float sway, float bob, float breath, float attackDuration, float strikeAt, float recoil,
            PortraitPose windup, PortraitPose strike, PortraitPose collapse)
        {
            this.idleRate = idleRate;
            this.sway = sway;
            this.bob = bob;
            this.breath = breath;
            AttackDuration = attackDuration;
            this.strikeAt = strikeAt;
            this.recoil = recoil;
            this.windup = windup;
            this.strike = strike;
            this.collapse = collapse;
        }

        public static EnemyPortraitMotion ForEnemy(string id)
        {
            switch (id)
            {
                case "boneguard":
                    return Boneguard;
                case "cave-stalker":
                    return CaveStalker;
                case "hex-witch":
                    return HexWitch;
                case "rotting-brute":
                    return RottingBrute;
                case "hollow-knight":
                    return HollowKnight;
                default:
                    return Gloomling;
            }
        }

        public PortraitPose Idle(float time)
        {
            float breathe = Mathf.Sin(time * idleRate);
            float rock = Mathf.Sin(time * idleRate * 0.5f);
            return new PortraitPose(rock * sway, breathe * bob, rock * sway, -breathe * breath * 0.7f, breathe * breath);
        }

        public PortraitPose Telegraph(PortraitPose from, PortraitPose idle, float progress)
        {
            PortraitPose poised = PortraitPose.Lerp(from, windup, 0.72f);
            if (progress < 0.58f)
            {
                return PortraitPose.Lerp(from, poised, Mathf.SmoothStep(0f, 1f, progress / 0.58f));
            }

            return PortraitPose.Lerp(poised, idle, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.58f, 1f, progress)));
        }

        public PortraitPose Attack(PortraitPose from, PortraitPose idle, float progress)
        {
            return PortraitPose.WindUpAndRelease(from, windup, strike, idle, progress, strikeAt * 0.72f, strikeAt);
        }

        public PortraitPose Hit(PortraitPose from, PortraitPose idle, float progress)
        {
            PortraitPose flinch = new PortraitPose(-recoil, -recoil * 0.32f, recoil * 0.62f, 0.08f, -0.10f);
            PortraitPose rebound = new PortraitPose(recoil * 0.26f, 2f, recoil * -0.21f, -0.03f, 0.05f);
            return PortraitPose.WindUpAndRelease(from, flinch, rebound, idle, progress, 0.19f, 0.54f);
        }

        public PortraitPose Interrupt(PortraitPose from, PortraitPose idle, float progress)
        {
            PortraitPose recoilPose = new PortraitPose(-recoil * 1.35f, 7f, recoil * 0.70f, 0.08f, -0.12f);
            return PortraitPose.WindUpAndRelease(from, windup, recoilPose, idle, progress, 0.22f, 0.43f);
        }

        public PortraitPose Death(PortraitPose from, float progress)
        {
            PortraitPose lastFlinch = new PortraitPose(-recoil * 0.45f, 4f, recoil * 0.38f, -0.06f, 0.08f);
            return PortraitPose.WindUpAndRelease(from, lastFlinch, collapse, collapse, progress, 0.16f, 0.89f);
        }
    }
}
