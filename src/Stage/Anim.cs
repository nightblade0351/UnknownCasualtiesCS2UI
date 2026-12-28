using System;
using System.Collections.Generic;

namespace UCCS2.Stage
{
    /// <summary>程序化动画片段库。所有姿势都是「骨骼欧拉角关键帧 + 平滑插值」。</summary>
    public static class Anim
    {
        public const string IdleEmptyA = "empty_a";
        public const string IdleEmptyB = "empty_b";
        public const string IdleEmptyC = "empty_c";
        public const string Intro = "intro";
        public const string ToolIdle = "tool_idle";
        public const string ToolSwing = "tool_swing";
        public const string PistolIdle = "pistol_idle";
        public const string PistolRaise = "pistol_raise";
        public const string RifleIdle = "rifle_idle";
        public const string RifleInspect = "rifle_inspect";
        public const string ShotgunIdle = "shotgun_idle";
        public const string ShotgunPump = "shotgun_pump";
        public const string KnifeIdle = "knife_idle";
        public const string KnifeFlip = "knife_flip";

        private static Dictionary<string, Clip> _clips;

        public static Clip Get(string name)
        {
            if (_clips == null) BuildAll();
            Clip c;
            return _clips.TryGetValue(name, out c) ? c : null;
        }

        // ------------------------------------------------------------------
        //  小工具
        // ------------------------------------------------------------------
        private static float[] Base()
        {
            float[] p = PoseUtil.New();
            // 自然站姿：手臂微张、肘部微屈、双腿微分
            PoseUtil.Set(p, J.ArmL, -5f, 0f, -7f);
            PoseUtil.Set(p, J.ForeL, -14f, 0f, 0f);
            PoseUtil.Set(p, J.HandL, 0f, 0f, 0f);
            PoseUtil.Set(p, J.ArmR, -5f, 0f, 7f);
            PoseUtil.Set(p, J.ForeR, -14f, 0f, 0f);
            PoseUtil.Set(p, J.HandR, 0f, 0f, 0f);
            PoseUtil.Set(p, J.ThighL, -1f, 0f, -3f);
            PoseUtil.Set(p, J.ShinL, 3f, 0f, 0f);
            PoseUtil.Set(p, J.ThighR, -1f, 0f, 3f);
            PoseUtil.Set(p, J.ShinR, 3f, 0f, 0f);
            PoseUtil.Set(p, J.FootL, 0f, -4f, 0f);
            PoseUtil.Set(p, J.FootR, 0f, 4f, 0f);
            PoseUtil.Weapon(p, 34f, 10f, 0f);
            return p;
        }

        /// <summary>在 base 的副本上覆盖若干骨骼：参数成组 (骨骼, x, y, z)。</summary>
        private static float[] K(float[] basePose, params float[] ov)
        {
            float[] p = PoseUtil.New();
            PoseUtil.Copy(basePose, p);
            for (int i = 0; i + 3 < ov.Length; i += 4)
            {
                int j = (int)ov[i];
                PoseUtil.Set(p, j, ov[i + 1], ov[i + 2], ov[i + 3]);
            }
            return p;
        }

        private static float[] RootAt(float[] src, float rx, float ry, float rz)
        {
            float[] p = PoseUtil.New();
            PoseUtil.Copy(src, p);
            int i = J.Count * 3;
            p[i] = rx; p[i + 1] = ry; p[i + 2] = rz;
            return p;
        }

        private static Clip C(string name, bool loop, float[] times, params float[][] poses)
        {
            return Clip.Make(name, loop, times, poses);
        }

        // ------------------------------------------------------------------
        //  空手（Exp 默认）
        // ------------------------------------------------------------------
        private static Clip MakeEmptyA()
        {
            float[] b = Base();
            float[] a = K(b, J.Chest, -1f, 0f, 0f, J.Head, 2f, 0f, 0f, J.Spine, 1f, 0f, 0f);
            float[] c = K(b, J.Chest, 2.5f, 0f, 0f, J.Head, -2f, 0f, 0f, J.Spine, -1.5f, 0f, 0f,
                J.ArmL, -7f, 0f, -9f, J.ArmR, -7f, 0f, 9f);
            float[] d = K(b, J.Chest, 0.5f, 0f, 0f, J.Head, 0.5f, 0f, 0f, J.Spine, 0f, 0f, 0f);
            return C(IdleEmptyA, true, new float[] { 0f, 1.6f, 3.2f, 4.4f }, a, c, d, a);
        }

        private static Clip MakeEmptyB()
        {
            // 左右张望：先看右（角色自身右侧 = -yaw），再看左
            float[] b = Base();
            float[] a = K(b, J.Head, 0f, 0f, 0f, J.Chest, 0f, 0f, 0f);
            float[] r = K(b, J.Head, 3f, 34f, 0f, J.Neck, 0f, 14f, 0f, J.Chest, 0f, 10f, 0f, J.Spine, 0f, 5f, 0f,
                J.ShR, 0f, 0f, -3f);
            float[] l = K(b, J.Head, -2f, -38f, 0f, J.Neck, 0f, -16f, 0f, J.Chest, 0f, -12f, 0f, J.Spine, 0f, -6f, 0f,
                J.ShL, 0f, 0f, 3f);
            return C(IdleEmptyB, false, new float[] { 0f, 0.5f, 1.3f, 3.0f, 3.6f, 4.8f, 5.5f }, a, r, r, r, l, l, a);
        }

        private static Clip MakeEmptyC()
        {
            // 伸懒腰：双臂上举、挺胸、仰头，然后放下
            float[] b = Base();
            float[] a = K(b);
            float[] up = K(b, J.ArmL, -150f, 0f, -24f, J.ForeL, -22f, 0f, 0f,
                            J.ArmR, -150f, 0f, 24f, J.ForeR, -22f, 0f, 0f,
                            J.Chest, 7f, 0f, 0f, J.Spine, 4f, 0f, 0f, J.Head, 10f, 0f, 0f);
            float[] up2 = K(b, J.ArmL, -158f, 0f, -30f, J.ForeL, -14f, 0f, 0f,
                             J.ArmR, -158f, 0f, 30f, J.ForeR, -14f, 0f, 0f,
                             J.Chest, 9f, 0f, 0f, J.Spine, 5f, 0f, 0f, J.Head, 13f, 0f, 0f);
            return C(IdleEmptyC, false, new float[] { 0f, 0.9f, 2.0f, 2.9f, 3.7f }, a, up, up2, up, a);
        }

        // ------------------------------------------------------------------
        //  入场：转身（背对 → 转身面向镜头，CS2 式的登场动作）
        // ------------------------------------------------------------------
        private static Clip MakeIntro()
        {
            float[] b = Base();
            // 背对镜头站立（root yaw = 180）
            float[] back = RootAt(K(b, J.Head, 0f, -20f, 0f, J.Chest, 0f, -6f, 0f), 0.10f, 0f, 0f);
            PoseUtil.Set(back, J.Root, 0f, 180f, 0f);
            float[] back2 = RootAt(K(b, J.Head, 0f, 30f, 0f, J.Chest, 0f, 10f, 0f,
                J.ArmL, -9f, 0f, -10f, J.ArmR, -4f, 0f, 8f,
                J.ThighL, -12f, 0f, -3f, J.ShinL, 16f, 0f, 0f, J.ThighR, 4f, 0f, 3f, J.ShinR, 4f, 0f, 0f), 0.06f, 0f, 0f);
            PoseUtil.Set(back2, J.Root, -20f, 150f, 0f);
            float[] mid = K(b, J.Head, 0f, 10f, 0f, J.Chest, 2f, 8f, -3f,
                J.ArmL, -18f, 0f, -12f, J.ForeL, -24f, 0f, 0f,
                J.ArmR, 10f, 0f, 10f, J.ForeR, -20f, 0f, 0f,
                J.ThighL, -16f, 0f, -4f, J.ShinL, 22f, 0f, 0f, J.ThighR, 6f, 0f, 4f, J.ShinR, 12f, 0f, 0f);
            PoseUtil.Set(mid, J.Root, -70f, 70f, 0f);
            float[] over = K(b, J.Head, 2f, -6f, 0f, J.Chest, -3f, -4f, 2f,
                J.ArmL, -10f, 0f, -12f, J.ForeL, -22f, 0f, 0f,
                J.ArmR, -8f, 0f, 10f, J.ForeR, -18f, 0f, 0f,
                J.ThighL, -8f, 0f, -4f, J.ShinL, 12f, 0f, 0f, J.ThighR, 3f, 0f, 4f, J.ShinR, 8f, 0f, 0f);
            PoseUtil.Set(over, J.Root, 6f, -8f, 0f);
            float[] settle = K(b, J.Head, 1f, 0f, 0f, J.Chest, 1f, 0f, 0f,
                J.ThighL, -3f, 0f, -3f, J.ShinL, 5f, 0f, 0f, J.ThighR, -1f, 0f, 3f, J.ShinR, 3f, 0f, 0f);
            PoseUtil.Set(settle, J.Root, 0f, 3f, 0f);
            float[] end = K(b, J.Head, 0f, 0f, 0f, J.Chest, 0f, 0f, 0f);
            PoseUtil.Set(end, J.Root, 0f, 0f, 0f);
            return C(Intro, false, new float[] { 0f, 0.55f, 1.15f, 1.75f, 2.25f, 2.7f },
                back, back2, mid, over, settle, end);
        }

        // ------------------------------------------------------------------
        //  工具（十字镐 / 金属铲）：扛在右肩
        // ------------------------------------------------------------------
        private static float[] ToolHold(float[] b)
        {
            float[] p = K(b,
                J.ArmR, -30f, -10f, 10f, J.ForeR, -130f, 0f, 0f, J.HandR, 0f, 0f, -20f,
                J.ArmL, -8f, 0f, -10f, J.ForeL, -24f, 0f, 0f, J.HandL, 0f, 0f, 0f,
                J.Chest, 2f, -6f, 0f, J.Spine, 1f, -3f, 0f, J.Head, -2f, 8f, 0f,
                J.ThighL, -2f, 0f, -4f, J.ShinL, 4f, 0f, 0f, J.ThighR, -1f, 0f, 4f, J.ShinR, 2f, 0f, 0f);
            PoseUtil.Weapon(p, -28f, 0f, -14f);
            return p;
        }

        private static Clip MakeToolIdle()
        {
            float[] b = Base();
            float[] a = ToolHold(b);
            float[] c = K(ToolHold(b), J.Chest, 4f, -6f, 0f, J.Spine, 0f, -3f, 0f, J.Head, -4f, 12f, 0f,
                J.ArmR, -35f, -10f, 10f, J.ForeR, -126f, 0f, 0f, J.ShinR, 4f, 0f, 0f);
            PoseUtil.Weapon(c, -32f, 0f, -14f);
            return C(ToolIdle, true, new float[] { 0f, 2.0f, 4.0f }, a, c, a);
        }

        private static Clip MakeToolSwing()
        {
            float[] b = Base();
            float[] a = ToolHold(b);
            float[] up = K(b, J.ArmR, -110f, 0f, 20f, J.ForeR, -80f, 0f, 0f, J.HandR, 0f, 0f, 0f,
                J.ArmL, -34f, 0f, -14f, J.ForeL, -34f, 0f, 0f,
                J.Chest, 8f, 10f, 0f, J.Spine, 4f, 5f, 0f, J.Head, 6f, -6f, 0f,
                J.ThighL, -2f, 0f, -4f, J.ShinL, 4f, 0f, 0f, J.ThighR, -1f, 0f, 4f, J.ShinR, 2f, 0f, 0f);
            PoseUtil.Weapon(up, -95f, 0f, -10f);
            float[] hit = K(b, J.ArmR, -58f, 10f, 12f, J.ForeR, -26f, 0f, 0f, J.HandR, 0f, 0f, 0f,
                J.ArmL, -18f, 0f, -10f, J.ForeL, -26f, 0f, 0f,
                J.Chest, -14f, -12f, 0f, J.Spine, -8f, -6f, 0f, J.Head, 8f, 6f, 0f,
                J.ThighL, -14f, 0f, -4f, J.ShinL, 20f, 0f, 0f, J.ThighR, 4f, 0f, 4f, J.ShinR, 8f, 0f, 0f);
            PoseUtil.Weapon(hit, 52f, 4f, -6f);
            return C(ToolSwing, false, new float[] { 0f, 0.55f, 0.78f, 1.25f, 1.9f }, a, up, hit, hit, a);
        }

        // ------------------------------------------------------------------
        //  手枪：双手低位持握
        // ------------------------------------------------------------------
        private static float[] PistolHold(float[] b)
        {
            float[] p = K(b,
                J.ArmR, 0f, 0f, -40f, J.ForeR, -105f, 0f, 0f, J.HandR, 0f, 0f, 0f,
                J.ArmL, -25f, 50f, -10f, J.ForeL, -80f, 0f, 0f, J.HandL, 0f, 0f, 0f,
                J.Chest, 0f, -5f, 0f, J.Head, -2f, 5f, 0f,
                J.ThighL, -3f, 0f, -4f, J.ShinL, 5f, 0f, 0f, J.ThighR, 2f, 0f, 4f, J.ShinR, 3f, 0f, 0f);
            PoseUtil.Weapon(p, -2f, -2f, -3f);
            return p;
        }

        private static Clip MakePistolIdle()
        {
            float[] b = Base();
            float[] a = PistolHold(b);
            float[] c = K(PistolHold(b), J.Chest, 2f, -5f, 0f, J.ArmR, 1f, 0f, -40f, J.ArmL, -25f, 50f, -10f,
                J.Head, -3f, 7f, 0f, J.Spine, 1f, 0f, 0f);
            PoseUtil.Weapon(c, -4f, -2f, -3f);
            return C(PistolIdle, true, new float[] { 0f, 2.4f, 4.8f }, a, c, a);
        }

        private static Clip MakePistolRaise()
        {
            float[] b = Base();
            float[] a = PistolHold(b);
            float[] aim = K(b, J.ArmR, -84f, 0f, 4f, J.ForeR, -6f, 0f, 0f,
                J.ArmL, -80f, 46f, -4f, J.ForeL, -22f, 0f, 0f,
                J.Chest, 0f, -8f, 0f, J.Head, -2f, 8f, 0f);
            PoseUtil.Weapon(aim, 0f, -2f, 0f);
            return C(PistolRaise, false, new float[] { 0f, 0.5f, 1.3f, 1.9f, 2.4f }, a, aim, aim, a, a);
        }

        // ------------------------------------------------------------------
        //  步枪：抵肩
        // ------------------------------------------------------------------
        private static float[] RifleHold(float[] b)
        {
            float[] p = K(b,
                J.ArmR, 20f, -40f, 50f, J.ForeR, -130f, 0f, 0f, J.HandR, 0f, 0f, 0f,
                J.ArmL, -55f, 0f, 30f, J.ForeL, -35f, 0f, 0f, J.HandL, 0f, 0f, 0f,
                J.Chest, 2f, -10f, 0f, J.Spine, 0f, -5f, 0f, J.Head, -3f, 12f, 0f,
                J.ThighL, -4f, 0f, -5f, J.ShinL, 6f, 0f, 0f, J.ThighR, 3f, 0f, 5f, J.ShinR, 4f, 0f, 0f);
            PoseUtil.Weapon(p, -4f, -16f, 4f);
            return p;
        }

        private static Clip MakeRifleIdle()
        {
            float[] b = Base();
            float[] a = RifleHold(b);
            float[] c = K(RifleHold(b), J.Chest, 4f, -10f, 0f, J.Head, -5f, 14f, 0f, J.ArmR, 21f, -40f, 50f,
                J.Spine, 1f, -6f, 0f);
            PoseUtil.Weapon(c, -6f, -16f, 4f);
            return C(RifleIdle, true, new float[] { 0f, 2.6f, 5.2f }, a, c, a);
        }

        private static Clip MakeRifleInspect()
        {
            float[] b = Base();
            float[] a = RifleHold(b);
            float[] look = K(b, J.ArmR, -20f, -40f, 40f, J.ForeR, -110f, 0f, 0f,
                J.ArmL, -60f, 0f, 30f, J.ForeL, -50f, 0f, 0f,
                J.Chest, 3f, 6f, 0f, J.Head, 8f, -6f, 0f);
            PoseUtil.Weapon(look, 14f, -52f, -26f);
            return C(RifleInspect, false, new float[] { 0f, 0.6f, 1.5f, 2.1f, 2.7f }, a, look, look, a, a);
        }

        // ------------------------------------------------------------------
        //  泵动霰弹枪：斜抱胸前
        // ------------------------------------------------------------------
        private static float[] ShotgunHold(float[] b)
        {
            float[] p = K(b,
                J.ArmR, 20f, -30f, 30f, J.ForeR, -125f, 0f, 0f, J.HandR, 0f, 0f, 0f,
                J.ArmL, -35f, 60f, -30f, J.ForeL, -45f, 0f, 0f, J.HandL, 0f, 0f, 0f,
                J.Chest, 1f, -8f, 0f, J.Spine, 0f, -4f, 0f, J.Head, -2f, 9f, 0f,
                J.ThighL, -3f, 0f, -5f, J.ShinL, 5f, 0f, 0f, J.ThighR, 2f, 0f, 5f, J.ShinR, 3f, 0f, 0f);
            PoseUtil.Weapon(p, -8f, -24f, 6f);
            return p;
        }

        private static Clip MakeShotgunIdle()
        {
            float[] b = Base();
            float[] a = ShotgunHold(b);
            float[] c = K(ShotgunHold(b), J.Chest, 3f, -8f, 0f, J.Head, -4f, 11f, 0f,
                J.ArmR, 21f, -30f, 30f, J.ArmL, -35f, 60f, -30f);
            PoseUtil.Weapon(c, -10f, -24f, 6f);
            return C(ShotgunIdle, true, new float[] { 0f, 2.2f, 4.4f }, a, c, a);
        }

        private static Clip MakeShotgunPump()
        {
            float[] b = Base();
            float[] a = ShotgunHold(b);
            float[] fwd = K(ShotgunHold(b), J.ArmL, -47f, 60f, -30f, J.ForeL, -35f, 0f, 0f);
            float[] back = K(ShotgunHold(b), J.ArmL, -27f, 60f, -30f, J.ForeL, -75f, 0f, 0f, J.Chest, 2f, -4f, 0f);
            return C(ShotgunPump, false, new float[] { 0f, 0.35f, 0.7f, 1.05f, 1.5f }, a, fwd, back, fwd, a);
        }

        // ------------------------------------------------------------------
        //  近战砍刀：反手低持
        // ------------------------------------------------------------------
        private static float[] KnifeHold(float[] b)
        {
            float[] p = K(b,
                J.ArmR, -26f, 0f, 14f, J.ForeR, -56f, 0f, -18f, J.HandR, 0f, -30f, 0f,
                J.ArmL, -8f, 0f, -10f, J.ForeL, -22f, 0f, 0f,
                J.Chest, 0f, -10f, 0f, J.Spine, 0f, -5f, 0f, J.Head, -2f, 10f, 0f,
                J.ThighL, -4f, 0f, -5f, J.ShinL, 6f, 0f, 0f, J.ThighR, 2f, 0f, 5f, J.ShinR, 4f, 0f, 0f);
            PoseUtil.Weapon(p, 8f, -46f, -38f);
            return p;
        }

        private static Clip MakeKnifeIdle()
        {
            float[] b = Base();
            float[] a = KnifeHold(b);
            float[] c = K(KnifeHold(b), J.Chest, 2f, -10f, 0f, J.ArmR, -29f, 0f, 14f, J.ForeR, -60f, 0f, -18f,
                J.Head, -3f, 12f, 0f);
            return C(KnifeIdle, true, new float[] { 0f, 2.2f, 4.4f }, a, c, a);
        }

        private static Clip MakeKnifeFlip()
        {
            float[] b = Base();
            float[] a = KnifeHold(b);
            float[] up = K(KnifeHold(b), J.ArmR, -52f, 0f, 14f, J.ForeR, -72f, 0f, -10f, J.HandR, 0f, 0f, 0f,
                J.Chest, 0f, -4f, 0f, J.Head, 4f, 6f, 0f);
            PoseUtil.Weapon(up, 180f, -46f, -38f);
            float[] up2 = K(KnifeHold(b), J.ArmR, -50f, 0f, 14f, J.ForeR, -70f, 0f, -10f, J.HandR, 0f, 0f, 0f,
                J.Chest, 0f, -4f, 0f, J.Head, 4f, 6f, 0f);
            PoseUtil.Weapon(up2, 360f, -46f, -38f);
            return C(KnifeFlip, false, new float[] { 0f, 0.5f, 1.25f, 1.6f, 2.0f }, a, up, up2, up2, a);
        }

        private static void BuildAll()
        {
            _clips = new Dictionary<string, Clip>();
            Add(MakeIntro());
            Add(MakeEmptyA()); Add(MakeEmptyB()); Add(MakeEmptyC());
            Add(MakeToolIdle()); Add(MakeToolSwing());
            Add(MakePistolIdle()); Add(MakePistolRaise());
            Add(MakeRifleIdle()); Add(MakeRifleInspect());
            Add(MakeShotgunIdle()); Add(MakeShotgunPump());
            Add(MakeKnifeIdle()); Add(MakeKnifeFlip());
        }

        private static void Add(Clip c) { _clips[c.name] = c; }
    }

    /// <summary>根据武器选择待机片段 + 偶发表演片段。</summary>
    public static class AnimSets
    {
        public const string Empty = "none";
        public const string Tool = "tool";
        public const string Pistol = "pistol";
        public const string Rifle = "rifle";
        public const string Shotgun = "shotgun";
        public const string Knife = "knife";

        public static string SetForWeapon(string weaponId)
        {
            if (weaponId == "pickaxe" || weaponId == "shovel") return Tool;
            if (weaponId == "pistol") return Pistol;
            if (weaponId == "rifle") return Rifle;
            if (weaponId == "shotgun") return Shotgun;
            if (weaponId == "machete") return Knife;
            return Empty;
        }

        public static string IdleClip(string set)
        {
            switch (set)
            {
                case Tool: return Anim.ToolIdle;
                case Pistol: return Anim.PistolIdle;
                case Rifle: return Anim.RifleIdle;
                case Shotgun: return Anim.ShotgunIdle;
                case Knife: return Anim.KnifeIdle;
            }
            return Anim.IdleEmptyA;
        }

        public static string ExtraClip(string set)
        {
            switch (set)
            {
                case Tool: return Anim.ToolSwing;
                case Pistol: return Anim.PistolRaise;
                case Rifle: return Anim.RifleInspect;
                case Shotgun: return Anim.ShotgunPump;
                case Knife: return Anim.KnifeFlip;
            }
            return Anim.IdleEmptyB;
        }
    }
}