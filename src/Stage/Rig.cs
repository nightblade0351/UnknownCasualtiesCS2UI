using System;
using System.Collections.Generic;

namespace UCCS2.Stage
{
    /// <summary>骨骼索引。</summary>
    public static class J
    {
        public const int Root = 0, Pelvis = 1, Spine = 2, Chest = 3, Neck = 4, Head = 5;
        public const int ShL = 6, ArmL = 7, ForeL = 8, HandL = 9;
        public const int ShR = 10, ArmR = 11, ForeR = 12, HandR = 13;
        public const int ThighL = 14, ShinL = 15, FootL = 16;
        public const int ThighR = 17, ShinR = 18, FootR = 19;
        public const int Weapon = 20;
        public const int Count = 21;
    }

    public class Skel
    {
        public int[] parent = new int[J.Count];
        public V3[] rest = new V3[J.Count];

        public Skel()
        {
            for (int i = 0; i < J.Count; i++) { parent[i] = -1; rest[i] = new V3(0, 0, 0); }
            parent[J.Pelvis] = J.Root;
            parent[J.Spine] = J.Pelvis; parent[J.Chest] = J.Spine; parent[J.Neck] = J.Chest; parent[J.Head] = J.Neck;
            parent[J.ShL] = J.Chest; parent[J.ArmL] = J.ShL; parent[J.ForeL] = J.ArmL; parent[J.HandL] = J.ForeL;
            parent[J.ShR] = J.Chest; parent[J.ArmR] = J.ShR; parent[J.ForeR] = J.ArmR; parent[J.HandR] = J.ForeR;
            parent[J.ThighL] = J.Pelvis; parent[J.ShinL] = J.ThighL; parent[J.FootL] = J.ShinL;
            parent[J.ThighR] = J.Pelvis; parent[J.ShinR] = J.ThighR; parent[J.FootR] = J.ShinR;
            parent[J.Weapon] = J.HandR;

            // 默认体型（Exp，约 1.62 m）；其它角色通过 Scale 方法整体缩放
            rest[J.Pelvis] = new V3(0f, 0.86f, 0f);
            rest[J.Spine] = new V3(0f, 0.10f, 0f);
            rest[J.Chest] = new V3(0f, 0.14f, 0f);
            rest[J.Neck] = new V3(0f, 0.22f, 0f);
            rest[J.Head] = new V3(0f, 0.05f, 0f);
            rest[J.ShL] = new V3(-0.185f, 0.155f, 0f);
            rest[J.ArmL] = new V3(-0.035f, -0.01f, 0f);
            rest[J.ForeL] = new V3(0f, -0.25f, 0f);
            rest[J.HandL] = new V3(0f, -0.235f, 0f);
            rest[J.ShR] = new V3(0.185f, 0.155f, 0f);
            rest[J.ArmR] = new V3(0.035f, -0.01f, 0f);
            rest[J.ForeR] = new V3(0f, -0.25f, 0f);
            rest[J.HandR] = new V3(0f, -0.235f, 0f);
            rest[J.ThighL] = new V3(-0.093f, -0.03f, 0f);
            rest[J.ShinL] = new V3(0f, -0.40f, 0f);
            rest[J.FootL] = new V3(0f, -0.38f, 0f);
            rest[J.ThighR] = new V3(0.093f, -0.03f, 0f);
            rest[J.ShinR] = new V3(0f, -0.40f, 0f);
            rest[J.FootR] = new V3(0f, -0.38f, 0f);
            rest[J.Weapon] = new V3(0f, -0.075f, 0.02f);
        }

        public Skel Clone()
        {
            Skel s = new Skel();
            for (int i = 0; i < J.Count; i++) { s.parent[i] = parent[i]; s.rest[i] = rest[i]; }
            return s;
        }

        public void Scale(float k)
        {
            for (int i = 0; i < J.Count; i++) rest[i] = rest[i] * k;
        }
    }

    /// <summary>姿势通道：每根骨骼 3 个欧拉角（度，先 Y 后 X 后 Z 的 Unity 顺序），末尾 3 个是根位移。</summary>
    public static class PoseUtil
    {
        public const int RootBase = J.Count * 3;
        public const int WeaponBase = J.Count * 3 + 3;
        public const int Channels = J.Count * 3 + 6;
        public static float[] New() { return new float[Channels]; }
        public static int Idx(int joint, int axis) { return joint * 3 + axis; }
        public static void Set(float[] p, int joint, float x, float y, float z) { int i = joint * 3; p[i] = x; p[i + 1] = y; p[i + 2] = z; }
        public static void Add(float[] p, int joint, float x, float y, float z) { int i = joint * 3; p[i] += x; p[i + 1] += y; p[i + 2] += z; }
        public static void Root(float[] p, float x, float y, float z) { int i = RootBase; p[i] = x; p[i + 1] = y; p[i + 2] = z; }
        /// <summary>武器在世界空间的目标朝向（欧拉角，度）；不随手臂旋转，便于摆姿势。</summary>
        public static void Weapon(float[] p, float x, float y, float z) { int i = WeaponBase; p[i] = x; p[i + 1] = y; p[i + 2] = z; }
        public static void Lerp(float[] a, float[] b, float t, float[] o)
        {
            for (int i = 0; i < o.Length; i++) o[i] = a[i] + (b[i] - a[i]) * t;
        }
        public static void Copy(float[] src, float[] dst) { Array.Copy(src, dst, src.Length); }
    }

    public class Clip
    {
        public string name;
        public bool loop;
        public float length;
        public float[] times;
        public float[][] poses;

        public static Clip Make(string name, bool loop, float[] times, float[][] poses)
        {
            Clip c = new Clip();
            c.name = name; c.loop = loop; c.times = times; c.poses = poses;
            c.length = times[times.Length - 1];
            return c;
        }

        public void Eval(float t, float[] o)
        {
            int n = times.Length;
            if (loop) { t = t % length; if (t < 0) t += length; }
            else if (t >= length) t = length;
            int k = 0;
            while (k < n - 2 && t > times[k + 1]) k++;
            float t0 = times[k], t1 = times[k + 1];
            float u = t1 > t0 ? (t - t0) / (t1 - t0) : 1f;
            if (u < 0) u = 0; if (u > 1) u = 1;
            u = u * u * (3f - 2f * u);
            float[] A = poses[k], B = poses[k + 1];
            for (int i = 0; i < o.Length; i++) o[i] = A[i] + (B[i] - A[i]) * u;
        }
    }

    /// <summary>姿势播放器：支持片段切换时的平滑过渡。</summary>
    public class Animator
    {
        private float[] _cur = PoseUtil.New();
        private float[] _snap = PoseUtil.New();
        private float[] _buf = PoseUtil.New();
        private float[] _buf2 = PoseUtil.New();
        public Clip clip;
        public float time;
        public float speed = 1f;
        private float _blend;
        private float _blendDur;
        private bool _blending;
        public bool finished;

        public void Play(Clip c, float blendSeconds, bool restart)
        {
            if (clip == c && !restart) return;
            if (blendSeconds > 0.001f && clip != null)
            {
                clip.Eval(time, _buf);
                PoseUtil.Copy(_buf, _snap);
                _blend = 0f; _blendDur = blendSeconds; _blending = true;
            }
            else _blending = false;
            clip = c; time = 0f; finished = false;
        }

        public void Update(float dt)
        {
            if (clip == null) return;
            time += dt * speed;
            if (!clip.loop && time >= clip.length) { time = clip.length; finished = true; }
            if (_blending)
            {
                _blend += dt;
                if (_blend >= _blendDur) _blending = false;
            }
        }

        public float[] Current()
        {
            if (clip == null) return _cur;
            clip.Eval(time, _buf2);
            if (_blending)
            {
                float u = _blend / _blendDur;
                u = u * u * (3f - 2f * u);
                PoseUtil.Lerp(_snap, _buf2, u, _cur);
                return _cur;
            }
            return _buf2;
        }
    }

    /// <summary>把姿势转换为各骨骼的世界矩阵。</summary>
    public static class SkelPose
    {
        public static void World(Skel skel, float[] pose, M4[] world)
        {
            int rootT = PoseUtil.RootBase;
            for (int i = 0; i < J.Count; i++)
            {
                int k = i * 3;
                M4 r = M4.Euler(pose[k], pose[k + 1], pose[k + 2]);
                V3 t = skel.rest[i];
                if (i == J.Root) t = t + new V3(pose[rootT], pose[rootT + 1], pose[rootT + 2]);
                M4 tr = M4.Translate(t.x, t.y, t.z);
                M4 local = M4.Mul(r, tr); // v' = v*R + t
                int p = skel.parent[i];
                world[i] = p < 0 ? local : M4.Mul(local, world[p]);
            }
            // 武器插槽：位置跟随右手掌心，朝向取姿势里给定的世界朝向
            int wb = PoseUtil.WeaponBase;
            V3 wp = world[J.HandR].Point(skel.rest[J.Weapon]);
            M4 wt = M4.Euler(pose[wb], pose[wb + 1], pose[wb + 2]);
            wt.m30 = wp.x; wt.m31 = wp.y; wt.m32 = wp.z;
            world[J.Weapon] = wt;
        }
    }
}