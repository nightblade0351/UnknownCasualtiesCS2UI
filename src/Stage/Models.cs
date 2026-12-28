using System;
using System.Collections.Generic;

namespace UCCS2.Stage
{
    public class Part
    {
        public int bone;
        public MeshData mesh;
        public Part(int bone, MeshData mesh) { this.bone = bone; this.mesh = mesh; }
    }

    public class CharDef
    {
        public string id;
        public Skel skel;
        public List<Part> parts = new List<Part>();
        public float height = 1.6f;
        public float centerY = 0.85f;
        public Part weaponPart;

        public void SetWeapon(string weaponId)
        {
            if (weaponPart != null) { parts.Remove(weaponPart); weaponPart = null; }
            MeshData md = Models.BuildWeapon(weaponId);
            if (md != null && md.VertCount > 0)
            {
                weaponPart = new Part(J.Weapon, md);
                parts.Add(weaponPart);
            }
        }
    }

    /// <summary>程序化角色/武器模型（造型参考：橄榄绿手绘战术风 + 防暴头盔 + 虫壳胸甲）。</summary>
    public static class Models
    {
        // 调色板
        public const int Ink = 0x241a17;
        public const int Olive = 0x6f7a48;
        public const int OliveDk = 0x4c5636;
        public const int OliveLt = 0x8b9759;
        public const int Teal = 0x2f4a44;
        public const int TealDk = 0x22332f;
        public const int Khaki = 0xb7a26a;
        public const int Yellow = 0xe0b23c;
        public const int Cloth = 0x4a5148;
        public const int ClothDk = 0x343a34;
        public const int ClothLt = 0x5d6656;
        public const int Leather = 0x5b4632;
        public const int BootDk = 0x2c2a26;
        public const int Glove = 0x38352f;
        public const int Metal = 0x9aa0a3;
        public const int MetalDk = 0x5d6469;
        public const int Gunmetal = 0x474d54;
        public const int Wood = 0x7a5a34;
        public const int WoodDk = 0x5c4126;
        public const int Shell = 0x7d8a52;
        public const int ShellDk = 0x5b663c;
        public const int ShellHi = 0xc4b266;
        public const int Helmet = 0x5f6b46;
        public const int HelmetDk = 0x3e4731;
        public const int HelmetHi = 0x7d8a5c;
        public const int Glass = 0x1b2a30;
        public const int FurExp = 0x8b8578;
        public const int FurExpDk = 0x6a6558;
        public const int FurMilky = 0xd8cec0;
        public const int FurMilkyDk = 0xb3a898;
        public const int DuneSkin = 0x6c8169;
        public const int DuneSkinDk = 0x4f6450;
        public const int DuneBelly = 0x9aa878;
        public const int EyeYellow = 0xf2c63e;
        public const int EyeCyan = 0x8fe0ea;
        public const int Nose = 0x2a2422;
        public const int InnerEar = 0xb87a74;

        public static CharDef Build(string kind)
        {
            if (kind == "milky") return BuildCanid("milky", 0.90f, FurMilky, FurMilkyDk, EyeCyan, 0.115f);
            if (kind == "dune") return BuildDune();
            return BuildCanid("exp", 1.0f, FurExp, FurExpDk, EyeYellow, 0.125f);
        }

        // ------------------------------------------------------------------
        //  犬科：Exp / Milky
        // ------------------------------------------------------------------
        private static CharDef BuildCanid(string id, float k, int fur, int furDk, int eye, float headR)
        {
            CharDef c = new CharDef();
            c.id = id; c.skel = new Skel(); c.skel.Scale(k); c.height = 1.66f * k; c.centerY = 0.86f * k;
            float s = k;

            // ---- 躯干（骨盆） ----
            MeshData pelvis = new MeshData();
            Mb.Ellipsoid(pelvis, M4.Identity(), new V3(0, -0.035f * s, 0), new V3(0.150f * s, 0.105f * s, 0.112f * s), ClothDk, 6, 12, Shade.Toon);
            Mb.Ellipsoid(pelvis, M4.Identity(), new V3(0, 0.005f * s, 0), new V3(0.158f * s, 0.030f * s, 0.120f * s), Leather, 4, 12, Shade.Toon);
            Mb.Box(pelvis, M4.Identity(), new V3(0.085f * s, -0.005f * s, 0.095f * s), new V3(0.032f * s, 0.035f * s, 0.022f * s), Khaki, Shade.Toon);
            Mb.Box(pelvis, M4.Identity(), new V3(-0.085f * s, -0.005f * s, 0.095f * s), new V3(0.032f * s, 0.035f * s, 0.022f * s), Khaki, Shade.Toon);
            c.parts.Add(new Part(J.Pelvis, pelvis));

            // ---- 腹部（脊柱） ----
            MeshData spine = new MeshData();
            Mb.Ellipsoid(spine, M4.Identity(), new V3(0, 0.02f * s, 0), new V3(0.142f * s, 0.115f * s, 0.105f * s), Cloth, 6, 12, Shade.Toon);
            // 虫壳腹甲（三片叠瓦）
            Mb.Ellipsoid(spine, M4.RotX(-8f), new V3(0, 0.085f * s, 0.050f * s), new V3(0.135f * s, 0.050f * s, 0.062f * s), ShellDk, 5, 12, Shade.Toon);
            Mb.Ellipsoid(spine, M4.RotX(-4f), new V3(0, 0.020f * s, 0.060f * s), new V3(0.140f * s, 0.052f * s, 0.066f * s), Shell, 5, 12, Shade.Toon);
            Mb.Ellipsoid(spine, M4.RotX(2f), new V3(0, -0.045f * s, 0.052f * s), new V3(0.128f * s, 0.048f * s, 0.062f * s), ShellDk, 5, 12, Shade.Toon);
            // 甲片上的黄色边饰
            Mb.Ellipsoid(spine, M4.RotX(-4f), new V3(0, 0.070f * s, 0.098f * s), new V3(0.070f * s, 0.010f * s, 0.018f * s), ShellHi, 3, 8, Shade.Toon);
            c.parts.Add(new Part(J.Spine, spine));

            // ---- 胸（胸腔 + 虫壳胸甲 + 背甲） ----
            MeshData chest = new MeshData();
            Mb.Ellipsoid(chest, M4.Identity(), new V3(0, 0.055f * s, 0), new V3(0.170f * s, 0.165f * s, 0.118f * s), ClothLt, 6, 12, Shade.Toon);
            // 前胸大甲片（两片交叠 + 脊线）
            Mb.Ellipsoid(chest, M4.RotX(-14f), new V3(0, 0.105f * s, 0.070f * s), new V3(0.158f * s, 0.070f * s, 0.072f * s), Shell, 6, 14, Shade.Toon);
            Mb.Ellipsoid(chest, M4.RotX(-4f), new V3(0, 0.020f * s, 0.088f * s), new V3(0.150f * s, 0.062f * s, 0.066f * s), ShellDk, 6, 14, Shade.Toon);
            // 甲脊（中缝）
            Mb.Box(chest, M4.RotX(-10f), new V3(0, 0.075f * s, 0.145f * s), new V3(0.012f * s, 0.085f * s, 0.012f * s), ShellHi, Shade.Toon);
            // 背甲
            Mb.Ellipsoid(chest, M4.Identity(), new V3(0, 0.060f * s, -0.060f * s), new V3(0.162f * s, 0.150f * s, 0.075f * s), ShellDk, 6, 12, Shade.Toon);
            // 背甲上的三道棘（位于肩胛）
            Mb.Cone(chest, M4.Identity(), new V3(0.060f * s, 0.190f * s, -0.060f * s), new V3(0.070f * s, 0.250f * s, -0.130f * s), 0.030f * s, 6, ShellHi, Shade.Toon);
            Mb.Cone(chest, M4.Identity(), new V3(-0.060f * s, 0.190f * s, -0.060f * s), new V3(-0.070f * s, 0.250f * s, -0.130f * s), 0.030f * s, 6, ShellHi, Shade.Toon);
            // 领口
            Mb.Ellipsoid(chest, M4.Identity(), new V3(0, 0.195f * s, 0), new V3(0.085f * s, 0.045f * s, 0.080f * s), OliveDk, 4, 10, Shade.Toon);
            c.parts.Add(new Part(J.Chest, chest));

            // ---- 颈 ----
            MeshData neck = new MeshData();
            Mb.Cyl(neck, M4.Identity(), new V3(0, -0.01f, 0), new V3(0, 0.075f * s, 0), 0.056f * s, 0.052f * s, 8, furDk, Shade.Toon, false, false);
            c.parts.Add(new Part(J.Neck, neck));

            // ---- 头 ----
            MeshData head = new MeshData();
            float hy = 0.115f * s;
            float hr = headR * s;
            Mb.Ellipsoid(head, M4.Identity(), new V3(0, hy, 0.005f * s), new V3(hr, hr * 0.92f, hr * 0.95f), fur, 8, 14, Shade.Toon);
            // 口鼻
            Mb.Ellipsoid(head, M4.Identity(), new V3(0, hy - 0.035f * s, hr * 0.92f), new V3(0.052f * s, 0.040f * s, 0.062f * s), fur, 5, 10, Shade.Toon);
            Mb.Ellipsoid(head, M4.Identity(), new V3(0, hy - 0.022f * s, hr * 0.92f + 0.058f * s), new V3(0.022f * s, 0.018f * s, 0.020f * s), Nose, 4, 8, Shade.Flat);
            // 嘴线
            Mb.Box(head, M4.Identity(), new V3(0, hy - 0.058f * s, hr * 0.92f + 0.030f * s), new V3(0.032f * s, 0.005f * s, 0.030f * s), furDk, Shade.Flat);
            // 眼睛
            Mb.Ellipsoid(head, M4.Identity(), new V3(0.050f * s, hy + 0.018f * s, hr * 0.93f + 0.010f * s), new V3(0.021f * s, 0.024f * s, 0.012f * s), eye, 4, 8, Shade.Flat);
            Mb.Ellipsoid(head, M4.Identity(), new V3(-0.050f * s, hy + 0.018f * s, hr * 0.93f + 0.010f * s), new V3(0.021f * s, 0.024f * s, 0.012f * s), eye, 4, 8, Shade.Flat);
            // 眉纹
            Mb.Box(head, M4.RotZ(-14f), new V3(0.050f * s, hy + 0.048f * s, hr * 0.93f), new V3(0.022f * s, 0.006f * s, 0.012f * s), furDk, Shade.Toon);
            Mb.Box(head, M4.RotZ(14f), new V3(-0.050f * s, hy + 0.048f * s, hr * 0.93f), new V3(0.022f * s, 0.006f * s, 0.012f * s), furDk, Shade.Toon);
            // 耳朵（从头盔两侧下方伸出）
            if (id == "milky")
            {
                Mb.Ellipsoid(head, M4.RotZ(-35f), new V3(0.115f * s, hy + 0.070f * s, -0.005f * s), new V3(0.028f * s, 0.058f * s, 0.020f * s), fur, 4, 8, Shade.Toon);
                Mb.Ellipsoid(head, M4.RotZ(35f), new V3(-0.115f * s, hy + 0.070f * s, -0.005f * s), new V3(0.028f * s, 0.058f * s, 0.020f * s), fur, 4, 8, Shade.Toon);
            }
            else
            {
                Mb.Cone(head, M4.Identity(), new V3(0.108f * s, hy + 0.055f * s, -0.010f * s), new V3(0.150f * s, hy + 0.155f * s, -0.015f * s), 0.036f * s, 6, furDk, Shade.Toon);
                Mb.Cone(head, M4.Identity(), new V3(-0.108f * s, hy + 0.055f * s, -0.010f * s), new V3(-0.150f * s, hy + 0.155f * s, -0.015f * s), 0.036f * s, 6, furDk, Shade.Toon);
            }
            BuildHelmet(head, s, hy, hr);
            c.parts.Add(new Part(J.Head, head));

            // ---- 肩甲（随上臂） ----
            AddShoulderPad(c, J.ArmL, s, -1f);
            AddShoulderPad(c, J.ArmR, s, 1f);

            // ---- 上臂 / 前臂 / 手 ----
            AddArm(c, J.ArmL, J.ForeL, J.HandL, s, furDk, Cloth, OliveDk);
            AddArm(c, J.ArmR, J.ForeR, J.HandR, s, furDk, Cloth, OliveDk);
            AddArm(c, J.ArmL, J.ForeL, J.HandL, s, furDk, Cloth, OliveDk);

            // ---- 腿 ----
            AddLeg(c, J.ThighL, J.ShinL, J.FootL, s);
            AddLeg(c, J.ThighR, J.ShinR, J.FootR, s);

            return c;
        }

        private static void BuildHelmet(MeshData head, float s, float hy, float hr)
        {
            // 盔顶
            Mb.Ellipsoid2(head, M4.Identity(), new V3(0, hy + 0.085f * s, -0.012f * s), new V3(hr + 0.018f * s, hr * 0.72f, hr + 0.024f * s), HelmetHi, Helmet, 7, 14, Shade.Toon);
            // 盔沿
            Mb.Ellipsoid(head, M4.Identity(), new V3(0, hy + 0.020f * s, 0.000f * s), new V3(hr + 0.040f * s, 0.024f * s, hr + 0.048f * s), HelmetDk, 4, 14, Shade.Toon);
            // 顶部前后脊
            Mb.Box(head, M4.RotX(-16f), new V3(0, hy + 0.150f * s, 0.015f * s), new V3(0.016f * s, 0.012f * s, 0.105f * s), HelmetDk, Shade.Toon);
            // 两侧耳罩
            Mb.Ellipsoid(head, M4.Identity(), new V3(hr + 0.022f * s, hy - 0.005f * s, 0.005f * s), new V3(0.030f * s, 0.050f * s, 0.052f * s), HelmetDk, 5, 8, Shade.Toon);
            Mb.Ellipsoid(head, M4.Identity(), new V3(-hr - 0.022f * s, hy - 0.005f * s, 0.005f * s), new V3(0.030f * s, 0.050f * s, 0.052f * s), HelmetDk, 5, 8, Shade.Toon);
            // 前额防暴面罩支架 + 半透明镜片
            Mb.Box(head, M4.RotX(-12f), new V3(0, hy + 0.040f * s, hr + 0.022f * s), new V3(hr * 0.72f, 0.016f * s, 0.018f * s), HelmetDk, Shade.Toon);
            Mb.Ellipsoid(head, M4.Identity(), new V3(0, hy + 0.004f * s, hr + 0.028f * s), new V3(hr * 0.52f, 0.024f * s, 0.010f * s), Glass, 4, 10, Shade.Glass);
            // 下颌带
            Mb.Box(head, M4.Identity(), new V3(hr - 0.004f * s, hy - 0.070f * s, 0.012f * s), new V3(0.009f * s, 0.050f * s, 0.020f * s), HelmetDk, Shade.Toon);
            Mb.Box(head, M4.Identity(), new V3(-hr + 0.004f * s, hy - 0.070f * s, 0.012f * s), new V3(0.009f * s, 0.050f * s, 0.020f * s), HelmetDk, Shade.Toon);
            // 下巴托
            Mb.Ellipsoid(head, M4.Identity(), new V3(0, hy - 0.105f * s, 0.045f * s), new V3(0.062f * s, 0.028f * s, 0.052f * s), HelmetDk, 4, 10, Shade.Toon);
        }

        private static void AddShoulderPad(CharDef c, int bone, float s, float side)
        {
            MeshData m = new MeshData();
            // 虫壳肩甲：两层甲片 + 一枚小棘
            Mb.Ellipsoid(m, M4.RotZ(side * -18f), new V3(side * 0.020f * s, 0.030f * s, 0), new V3(0.078f * s, 0.062f * s, 0.082f * s), Shell, 5, 12, Shade.Toon);
            Mb.Ellipsoid(m, M4.RotZ(side * -32f), new V3(side * 0.055f * s, 0.005f * s, 0), new V3(0.060f * s, 0.050f * s, 0.072f * s), ShellDk, 5, 12, Shade.Toon);
            Mb.Cone(m, M4.Identity(), new V3(side * 0.060f * s, 0.055f * s, 0), new V3(side * 0.125f * s, 0.110f * s, 0), 0.022f * s, 6, ShellHi, Shade.Toon);
            c.parts.Add(new Part(bone, m));
        }

        private static void AddArm(CharDef c, int arm, int fore, int hand, float s, int furDk, int cloth, int plate)
        {
            MeshData ua = new MeshData();
            Mb.Limb(ua, M4.Identity(), new V3(0, -0.02f * s, 0), new V3(0, -0.25f * s, 0), 0.054f * s, 0.046f * s, 7, cloth, Shade.Toon);
            c.parts.Add(new Part(arm, ua));

            MeshData fa = new MeshData();
            Mb.Limb(fa, M4.Identity(), new V3(0, 0f, 0), new V3(0, -0.235f * s, 0), 0.047f * s, 0.040f * s, 7, cloth, Shade.Toon);
            // 护腕甲
            Mb.Ellipsoid(fa, M4.Identity(), new V3(0, -0.105f * s, 0.006f * s), new V3(0.050f * s, 0.070f * s, 0.056f * s), plate, 5, 10, Shade.Toon);
            Mb.Box(fa, M4.Identity(), new V3(0, -0.165f * s, 0.0f), new V3(0.044f * s, 0.016f * s, 0.044f * s), Khaki, Shade.Toon);
            c.parts.Add(new Part(fore, fa));

            MeshData hd = new MeshData();
            Mb.Ellipsoid(hd, M4.Identity(), new V3(0, -0.030f * s, 0.004f * s), new V3(0.040f * s, 0.052f * s, 0.048f * s), Glove, 5, 10, Shade.Toon);
            Mb.Ellipsoid(hd, M4.Identity(), new V3(0, -0.058f * s, 0.020f * s), new V3(0.026f * s, 0.030f * s, 0.030f * s), Glove, 4, 8, Shade.Toon);
            c.parts.Add(new Part(hand, hd));
        }

        private static void AddLeg(CharDef c, int thigh, int shin, int foot, float s)
        {
            MeshData th = new MeshData();
            Mb.Limb(th, M4.Identity(), new V3(0, 0f, 0), new V3(0, -0.40f * s, 0), 0.077f * s, 0.060f * s, 8, Cloth, Shade.Toon);
            // 大腿侧袋
            Mb.Box(th, M4.Identity(), new V3(0.058f * s, -0.20f * s, 0.010f * s), new V3(0.022f * s, 0.055f * s, 0.040f * s), Khaki, Shade.Toon);
            c.parts.Add(new Part(thigh, th));

            MeshData sh = new MeshData();
            Mb.Limb(sh, M4.Identity(), new V3(0, 0f, 0), new V3(0, -0.36f * s, 0), 0.060f * s, 0.050f * s, 8, BootDk, Shade.Toon);
            // 护膝
            Mb.Ellipsoid(sh, M4.Identity(), new V3(0, 0.005f * s, 0.028f * s), new V3(0.060f * s, 0.058f * s, 0.062f * s), OliveDk, 5, 10, Shade.Toon);
            // 胫甲
            Mb.Ellipsoid(sh, M4.Identity(), new V3(0, -0.16f * s, 0.020f * s), new V3(0.055f * s, 0.110f * s, 0.058f * s), Olive, 5, 10, Shade.Toon);
            Mb.Box(sh, M4.Identity(), new V3(0, -0.08f * s, 0.048f * s), new V3(0.040f * s, 0.014f * s, 0.014f * s), Khaki, Shade.Toon);
            c.parts.Add(new Part(shin, sh));

            MeshData ft = new MeshData();
            Mb.Box(ft, M4.Identity(), new V3(0, -0.028f * s, 0.050f * s), new V3(0.050f * s, 0.030f * s, 0.095f * s), BootDk, Shade.Toon);
            Mb.Ellipsoid(ft, M4.Identity(), new V3(0, -0.030f * s, 0.135f * s), new V3(0.052f * s, 0.036f * s, 0.048f * s), OliveDk, 4, 10, Shade.Toon);
            Mb.Box(ft, M4.Identity(), new V3(0, -0.012f * s, 0.020f * s), new V3(0.054f * s, 0.020f * s, 0.060f * s), ClothDk, Shade.Toon);
            c.parts.Add(new Part(foot, ft));
        }

        // ------------------------------------------------------------------
        //  类昆虫科：Dune（沙丘）
        // ------------------------------------------------------------------
        private static CharDef BuildDune()
        {
            CharDef c = new CharDef();
            c.id = "dune"; c.skel = new Skel(); c.skel.Scale(1.02f); c.height = 1.72f; c.centerY = 0.88f;
            float s = 1.02f;

            MeshData pelvis = new MeshData();
            Mb.Ellipsoid(pelvis, M4.Identity(), new V3(0, -0.035f * s, 0), new V3(0.130f * s, 0.100f * s, 0.105f * s), DuneSkinDk, 6, 12, Shade.Toon);
            Mb.Ellipsoid(pelvis, M4.Identity(), new V3(0, 0.005f * s, 0), new V3(0.142f * s, 0.030f * s, 0.114f * s), Leather, 4, 12, Shade.Toon);
            Mb.Box(pelvis, M4.Identity(), new V3(0.080f * s, -0.005f * s, 0.088f * s), new V3(0.030f * s, 0.035f * s, 0.022f * s), Khaki, Shade.Toon);
            Mb.Box(pelvis, M4.Identity(), new V3(-0.080f * s, -0.005f * s, 0.088f * s), new V3(0.030f * s, 0.035f * s, 0.022f * s), Khaki, Shade.Toon);
            c.parts.Add(new Part(J.Pelvis, pelvis));

            MeshData spine = new MeshData();
            Mb.Ellipsoid(spine, M4.Identity(), new V3(0, 0.02f * s, 0), new V3(0.118f * s, 0.115f * s, 0.095f * s), DuneBelly, 6, 12, Shade.Toon);
            Mb.Ellipsoid(spine, M4.RotX(-8f), new V3(0, 0.085f * s, 0.045f * s), new V3(0.118f * s, 0.046f * s, 0.055f * s), ShellDk, 5, 12, Shade.Toon);
            Mb.Ellipsoid(spine, M4.RotX(-3f), new V3(0, 0.020f * s, 0.052f * s), new V3(0.122f * s, 0.048f * s, 0.060f * s), Shell, 5, 12, Shade.Toon);
            Mb.Ellipsoid(spine, M4.RotX(3f), new V3(0, -0.045f * s, 0.045f * s), new V3(0.112f * s, 0.044f * s, 0.056f * s), ShellDk, 5, 12, Shade.Toon);
            c.parts.Add(new Part(J.Spine, spine));

            MeshData chest = new MeshData();
            Mb.Ellipsoid(chest, M4.Identity(), new V3(0, 0.055f * s, 0), new V3(0.150f * s, 0.165f * s, 0.108f * s), DuneSkin, 6, 12, Shade.Toon);
            Mb.Ellipsoid(chest, M4.RotX(-14f), new V3(0, 0.100f * s, 0.062f * s), new V3(0.146f * s, 0.066f * s, 0.068f * s), Shell, 6, 14, Shade.Toon);
            Mb.Ellipsoid(chest, M4.RotX(-4f), new V3(0, 0.020f * s, 0.080f * s), new V3(0.138f * s, 0.058f * s, 0.062f * s), ShellDk, 6, 14, Shade.Toon);
            Mb.Box(chest, M4.RotX(-10f), new V3(0, 0.072f * s, 0.132f * s), new V3(0.011f * s, 0.080f * s, 0.011f * s), ShellHi, Shade.Toon);
            Mb.Ellipsoid(chest, M4.Identity(), new V3(0, 0.060f * s, -0.055f * s), new V3(0.148f * s, 0.150f * s, 0.072f * s), ShellDk, 6, 12, Shade.Toon);
            // 背棘三对（更长更尖）
            Mb.Cone(chest, M4.Identity(), new V3(0.070f * s, 0.190f * s, -0.055f * s), new V3(0.095f * s, 0.300f * s, -0.150f * s), 0.030f * s, 6, ShellHi, Shade.Toon);
            Mb.Cone(chest, M4.Identity(), new V3(-0.070f * s, 0.190f * s, -0.055f * s), new V3(-0.095f * s, 0.300f * s, -0.150f * s), 0.030f * s, 6, ShellHi, Shade.Toon);
            Mb.Cone(chest, M4.Identity(), new V3(0.050f * s, 0.110f * s, -0.095f * s), new V3(0.060f * s, 0.130f * s, -0.210f * s), 0.024f * s, 6, ShellDk, Shade.Toon);
            Mb.Cone(chest, M4.Identity(), new V3(-0.050f * s, 0.110f * s, -0.095f * s), new V3(-0.060f * s, 0.130f * s, -0.210f * s), 0.024f * s, 6, ShellDk, Shade.Toon);
            Mb.Ellipsoid(chest, M4.Identity(), new V3(0, 0.195f * s, 0), new V3(0.075f * s, 0.045f * s, 0.072f * s), ShellDk, 4, 10, Shade.Toon);
            c.parts.Add(new Part(J.Chest, chest));

            MeshData neck = new MeshData();
            Mb.Cyl(neck, M4.Identity(), new V3(0, -0.01f, 0), new V3(0, 0.085f * s, 0.010f), 0.050f * s, 0.046f * s, 8, DuneSkinDk, Shade.Toon, false, false);
            c.parts.Add(new Part(J.Neck, neck));

            MeshData head = new MeshData();
            float hy = 0.115f * s;
            Mb.Ellipsoid(head, M4.Identity(), new V3(0, hy, 0.010f * s), new V3(0.108f * s, 0.100f * s, 0.130f * s), DuneSkin, 8, 14, Shade.Toon);
            // 口器（一对大颚）
            Mb.Cone(head, M4.Identity(), new V3(0.048f * s, hy - 0.050f * s, 0.095f * s), new V3(0.030f * s, hy - 0.085f * s, 0.175f * s), 0.026f * s, 6, DuneSkinDk, Shade.Toon);
            Mb.Cone(head, M4.Identity(), new V3(-0.048f * s, hy - 0.050f * s, 0.095f * s), new V3(-0.030f * s, hy - 0.085f * s, 0.175f * s), 0.026f * s, 6, DuneSkinDk, Shade.Toon);
            // 复眼（四只）
            Mb.Ellipsoid(head, M4.Identity(), new V3(0.052f * s, hy + 0.010f * s, 0.112f * s), new V3(0.024f * s, 0.022f * s, 0.016f * s), EyeYellow, 4, 8, Shade.Flat);
            Mb.Ellipsoid(head, M4.Identity(), new V3(-0.052f * s, hy + 0.010f * s, 0.112f * s), new V3(0.024f * s, 0.022f * s, 0.016f * s), EyeYellow, 4, 8, Shade.Flat);
            Mb.Ellipsoid(head, M4.Identity(), new V3(0.034f * s, hy + 0.042f * s, 0.110f * s), new V3(0.013f * s, 0.012f * s, 0.010f * s), EyeCyan, 3, 6, Shade.Flat);
            Mb.Ellipsoid(head, M4.Identity(), new V3(-0.034f * s, hy + 0.042f * s, 0.110f * s), new V3(0.013f * s, 0.012f * s, 0.010f * s), EyeCyan, 3, 6, Shade.Flat);
            // 触角（穿过头盔两侧向上）
            Mb.Cone(head, M4.Identity(), new V3(0.090f * s, hy + 0.040f * s, -0.010f * s), new V3(0.200f * s, hy + 0.260f * s, -0.030f * s), 0.016f * s, 5, DuneSkinDk, Shade.Toon);
            Mb.Cone(head, M4.Identity(), new V3(-0.090f * s, hy + 0.040f * s, -0.010f * s), new V3(-0.200f * s, hy + 0.260f * s, -0.030f * s), 0.016f * s, 5, DuneSkinDk, Shade.Toon);
            BuildHelmet(head, s, hy, 0.112f);
            c.parts.Add(new Part(J.Head, head));

            AddShoulderPad(c, J.ArmL, s, -1f);
            AddShoulderPad(c, J.ArmR, s, 1f);
            AddArm(c, J.ArmL, J.ForeL, J.HandL, s, DuneSkinDk, DuneSkinDk, ShellDk);
            AddArm(c, J.ArmR, J.ForeR, J.HandR, s, DuneSkinDk, DuneSkinDk, ShellDk);
            AddLeg(c, J.ThighL, J.ShinL, J.FootL, s);
            AddLeg(c, J.ThighR, J.ShinR, J.FootR, s);
            return c;
        }

        // ------------------------------------------------------------------
        //  武器（武器插槽局部空间：握把在原点，+Z 朝前，+Y 朝上）
        // ------------------------------------------------------------------
        public static MeshData BuildWeapon(string id)
        {
            MeshData m = new MeshData();
            if (id == "pickaxe")
            {
                Mb.Cyl(m, M4.Identity(), new V3(0, -0.16f, 0), new V3(0, 0.52f, 0), 0.018f, 0.020f, 8, Wood, Shade.Toon, true, true);
                Mb.Cyl(m, M4.Identity(), new V3(0, -0.16f, 0), new V3(0, -0.02f, 0), 0.021f, 0.021f, 8, WoodDk, Shade.Toon, false, false);
                Mb.Box(m, M4.Identity(), new V3(0, 0.50f, 0), new V3(0.045f, 0.036f, 0.036f), MetalDk, Shade.Metal);
                Mb.Cone(m, M4.Identity(), new V3(0.040f, 0.50f, 0), new V3(0.26f, 0.455f, 0), 0.030f, 6, Metal, Shade.Metal);
                Mb.Cone(m, M4.Identity(), new V3(-0.040f, 0.50f, 0), new V3(-0.20f, 0.47f, 0), 0.030f, 6, Metal, Shade.Metal);
                return m;
            }
            if (id == "shovel")
            {
                Mb.Cyl(m, M4.Identity(), new V3(0, -0.05f, 0), new V3(0, 0.44f, 0), 0.018f, 0.018f, 8, Wood, Shade.Toon, true, true);
                Mb.Ellipsoid(m, M4.Identity(), new V3(0, -0.10f, 0), new V3(0.030f, 0.050f, 0.022f), WoodDk, 4, 8, Shade.Toon);
                Mb.Box(m, M4.RotZ(45f), new V3(0, 0.50f, 0), new V3(0.050f, 0.050f, 0.010f), Metal, Shade.Metal);
                Mb.Ellipsoid(m, M4.Identity(), new V3(0, 0.60f, 0), new V3(0.075f, 0.115f, 0.016f), Metal, 5, 10, Shade.Metal);
                Mb.Box(m, M4.Identity(), new V3(0, 0.52f, 0), new V3(0.030f, 0.030f, 0.020f), MetalDk, Shade.Metal);
                return m;
            }
            if (id == "pistol")
            {
                Mb.Box(m, M4.RotX(-14f), new V3(0, -0.035f, -0.010f), new V3(0.019f, 0.058f, 0.030f), Gunmetal, Shade.Metal);
                Mb.Box(m, M4.Identity(), new V3(0, 0.036f, 0.075f), new V3(0.021f, 0.024f, 0.125f), MetalDk, Shade.Metal);
                Mb.Box(m, M4.Identity(), new V3(0, 0.018f, 0.060f), new V3(0.017f, 0.012f, 0.085f), Gunmetal, Shade.Metal);
                Mb.Cyl(m, M4.Identity(), new V3(0, 0.036f, 0.19f), new V3(0, 0.036f, 0.215f), 0.012f, 0.012f, 8, Gunmetal, Shade.Metal, true, true);
                Mb.Box(m, M4.RotX(14f), new V3(0, -0.012f, 0.030f), new V3(0.009f, 0.026f, 0.030f), Gunmetal, Shade.Metal);
                return m;
            }
            if (id == "rifle")
            {
                // 机匣
                Mb.Box(m, M4.Identity(), new V3(0, 0.040f, 0.050f), new V3(0.026f, 0.038f, 0.150f), Gunmetal, Shade.Metal);
                // 枪管与护木
                Mb.Box(m, M4.Identity(), new V3(0, 0.045f, 0.300f), new V3(0.024f, 0.030f, 0.120f), WoodDk, Shade.Toon);
                Mb.Cyl(m, M4.Identity(), new V3(0, 0.050f, 0.400f), new V3(0, 0.050f, 0.560f), 0.013f, 0.012f, 8, MetalDk, Shade.Metal, true, true);
                // 准星
                Mb.Box(m, M4.Identity(), new V3(0, 0.078f, 0.500f), new V3(0.007f, 0.026f, 0.010f), Gunmetal, Shade.Metal);
                // 弹匣（弧形）
                Mb.Box(m, M4.RotX(24f), new V3(0, -0.045f, 0.100f), new V3(0.020f, 0.085f, 0.036f), MetalDk, Shade.Metal);
                // 握把
                Mb.Box(m, M4.RotX(-16f), new V3(0, -0.040f, -0.040f), new V3(0.019f, 0.062f, 0.028f), WoodDk, Shade.Toon);
                // 枪托
                Mb.Box(m, M4.Identity(), new V3(0, 0.010f, -0.170f), new V3(0.022f, 0.048f, 0.090f), Wood, Shade.Toon);
                Mb.Box(m, M4.Identity(), new V3(0, -0.010f, -0.260f), new V3(0.024f, 0.062f, 0.016f), WoodDk, Shade.Toon);
                // 机瞄准星
                Mb.Box(m, M4.Identity(), new V3(0, 0.082f, -0.040f), new V3(0.010f, 0.012f, 0.020f), Gunmetal, Shade.Metal);
                return m;
            }
            if (id == "shotgun")
            {
                Mb.Box(m, M4.Identity(), new V3(0, 0.042f, 0.040f), new V3(0.028f, 0.036f, 0.130f), Gunmetal, Shade.Metal);
                Mb.Cyl(m, M4.Identity(), new V3(0, 0.062f, 0.170f), new V3(0, 0.062f, 0.560f), 0.017f, 0.016f, 8, MetalDk, Shade.Metal, true, true);
                Mb.Cyl(m, M4.Identity(), new V3(0, 0.024f, 0.170f), new V3(0, 0.024f, 0.480f), 0.015f, 0.015f, 8, Gunmetal, Shade.Metal, true, true);
                // 泵动护木
                Mb.Box(m, M4.Identity(), new V3(0, 0.024f, 0.330f), new V3(0.030f, 0.030f, 0.095f), Wood, Shade.Toon);
                // 握把 + 枪托
                Mb.Box(m, M4.RotX(-18f), new V3(0, -0.040f, -0.045f), new V3(0.020f, 0.060f, 0.028f), WoodDk, Shade.Toon);
                Mb.Box(m, M4.Identity(), new V3(0, 0.012f, -0.165f), new V3(0.024f, 0.050f, 0.085f), Wood, Shade.Toon);
                Mb.Box(m, M4.Identity(), new V3(0, -0.008f, -0.250f), new V3(0.026f, 0.060f, 0.016f), WoodDk, Shade.Toon);
                return m;
            }
            if (id == "machete")
            {
                Mb.Cyl(m, M4.Identity(), new V3(0, -0.050f, 0), new V3(0, 0.050f, 0), 0.019f, 0.020f, 8, WoodDk, Shade.Toon, true, true);
                Mb.Box(m, M4.Identity(), new V3(0, 0.058f, 0), new V3(0.034f, 0.010f, 0.016f), MetalDk, Shade.Metal);
                // 刀身（前宽后窄，朝 +Y）
                Mb.Box(m, M4.Identity(), new V3(0.006f, 0.060f, 0), new V3(0.040f, 0.012f, 0.004f), Metal, Shade.Metal);
                Mb.Box(m, M4.RotX(0f), new V3(0.012f, 0.230f, 0), new V3(0.044f, 0.160f, 0.007f), Metal, Shade.Metal);
                Mb.Cone(m, M4.Identity(), new V3(0.014f, 0.390f, 0), new V3(0.034f, 0.500f, 0), 0.046f, 4, Metal, Shade.Metal);
                Mb.Box(m, M4.Identity(), new V3(-0.030f, 0.230f, 0), new V3(0.008f, 0.160f, 0.009f), MetalDk, Shade.Metal);
                return m;
            }
            if (id == "none") return m;
            return m;
        }
    }
}
