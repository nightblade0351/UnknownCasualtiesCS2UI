using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UCCS2.Stage;

namespace UCCS2
{
    /// <summary>主界面 3D 角色舞台：驱动骨骼动画、软光栅渲染并把结果贴到 RawImage。</summary>
    public class StageView : MonoBehaviour
    {
        public RawImage target;
        public int texW = 440;
        public int texH = 660;
        public int superSample = 1;

        private SoftRenderer _r;
        private Texture2D _tex;
        private Color32[] _pixels;

        private class Slot
        {
            public CharDef def;
            public Animator anim;
            public int characterIndex;
            public string weaponId = "none";
            public string idleSet = AnimSets.Empty;
            public string idleClip = Anim.IdleEmptyA;
            public string extraClip = Anim.IdleEmptyB;
            public float extraTimer = 8f;
            public float returnTimer = -1f;
            public int emptyCycle = 0;
            public float phase;
            public Vector3 worldPos;
            public float yaw;          // 面向角度（除主角色外稍微面向中心）
            public float scale = 1f;
        }

        private readonly Slot[] _slots = new Slot[4];
        private int _slotCount = 1;
        private int _mainCharacter = 0;
        private int _mapIndex = -1;
        private bool _introPlayed;
        private float _introSkip;
        private float _nextRender;
        private float _lastTime;
        private float _lastYawAdd;
        public Action<float> OnTimeAdvance;

        public int MainCharacter { get { return _mainCharacter; } }
        public string MainWeapon { get { return _slots[0] != null ? _slots[0].weaponId : "none"; } }
        public string MainIdleSet { get { return _slots[0] != null ? _slots[0].idleSet : AnimSets.Empty; } }
        public int MapIndex { get { return _mapIndex; } }
        public int SlotCount { get { return _slotCount; } }

        public void Init()
        {
            _r = new SoftRenderer(texW, texH, Mathf.Clamp(superSample, 1, 2));
            _r.SetCamera(new V3(0f, 0.92f, 4.35f), new V3(0f, 0.84f, 0f), 23f);
            _tex = new Texture2D(texW, texH, TextureFormat.RGBA32, false, true);
            _tex.wrapMode = TextureWrapMode.Clamp;
            _tex.filterMode = FilterMode.Bilinear;
            _pixels = new Color32[texW * texH];
            if (target != null)
            {
                target.texture = _tex;
                target.color = Color.white;
            }
            _lastTime = Time.unscaledTime;
        }

        public void SetMap(int mapIndex) { _mapIndex = mapIndex; }

        /// <summary>设置主角色外观（切换角色 / 武器 / 播放入场转身）。</summary>
        public void SetMain(int characterIndex, string weaponId, bool playIntro)
        {
            Slot s = EnsureSlot(0, characterIndex);
            bool changedChar = s.characterIndex != characterIndex || s.def == null;
            if (changedChar)
            {
                s.characterIndex = characterIndex;
                s.def = Models.Build(Store.CharIds[characterIndex]);
            }
            s.weaponId = string.IsNullOrEmpty(weaponId) ? "none" : weaponId;
            s.def.SetWeapon(s.weaponId);
            s.idleSet = AnimSets.SetForWeapon(s.weaponId);
            s.idleClip = AnimSets.IdleClip(s.idleSet);
            s.extraClip = AnimSets.ExtraClip(s.idleSet);
            if (s.anim == null) s.anim = new Animator();
            _mainCharacter = characterIndex;
            if (playIntro)
            {
                s.anim.Play(Anim.Get(Anim.Intro), 0f, true);
                s.anim.speed = 1f;
                _introPlayed = true;
                _introSkip = Anim.Get(Anim.Intro).length - 0.35f;
            }
            else
            {
                s.anim.Play(Anim.Get(s.idleClip), 0.35f, false);
            }
            _nextRender = 0f;
        }

        /// <summary>更新联机大厅成员（最多 4 个，含自己）。members[0] 忽略。</summary>
        public void SetExtras(List<int> memberCharacters)
        {
            int want = 1 + (memberCharacters != null ? Mathf.Min(memberCharacters.Count, 3) : 0);
            if (want == _slotCount && _slots[1] != null) return;
            _slotCount = want;
            for (int i = 1; i < 4; i++)
            {
                if (i < _slotCount)
                {
                    int ci = memberCharacters[i - 1] % 3;
                    Slot s = EnsureSlot(i, ci);
                    s.phase = i * 1.7f;
                    if (s.anim == null) s.anim = new Animator();
                    if (s.def == null) s.def = Models.Build(Store.CharIds[ci]);
                    s.def.SetWeapon("none");
                    s.idleSet = AnimSets.Empty; s.idleClip = Anim.IdleEmptyA; s.extraClip = Anim.IdleEmptyB;
                    s.anim.Play(Anim.Get(s.idleClip), 0f, true);
                    s.anim.time = i * 0.9f;
                }
            }
            // 站位：队友站在主角色后方两侧
            Vector3[] extraPos = { new Vector3(-0.62f, 0f, -0.42f), new Vector3(0.62f, 0f, -0.42f), new Vector3(0f, 0f, -0.85f) };
            float[] extraYaw = { 16f, -16f, 0f };
            for (int i = 1; i < _slotCount; i++)
            {
                _slots[i].worldPos = extraPos[i - 1];
                _slots[i].yaw = extraYaw[i - 1];
                _slots[i].scale = 0.98f;
            }
            if (_slots[0] != null)
            {
                _slots[0].worldPos = _slotCount > 1 ? new Vector3(-0.02f, 0f, 0.22f) : Vector3.zero;
            }
            // 人多时把相机拉远一点，保证所有人都入画
            float dist = _slotCount > 1 ? 5.05f : 4.35f;
            _r.SetCamera(new V3(0f, 0.92f, dist), new V3(0f, 0.84f, 0f), 23f);
            _nextRender = 0f;
        }

        private Slot EnsureSlot(int i, int characterIndex)
        {
            if (_slots[i] == null)
            {
                _slots[i] = new Slot();
                _slots[i].characterIndex = -1;
            }
            return _slots[i];
        }

        private void Update()
        {
            if (_r == null) return;
            float now = Time.unscaledTime;
            float dt = Mathf.Min(now - _lastTime, 0.05f);
            _lastTime = now;
            if (dt <= 0f) return;
            Step(dt, now);
            if (now >= _nextRender)
            {
                bool busy = _slots[0] != null && _slots[0].anim != null && _slots[0].anim.clip != null && _slots[0].anim.clip.name == Anim.Intro && _slots[0].anim.time < Anim.Get(Anim.Intro).length;
                float interval = busy ? 1f / 50f : 1f / 30f;
                _nextRender = now + interval;
                Render();
            }
        }

        private void Step(float dt, float now)
        {
            for (int i = 0; i < _slotCount; i++)
            {
                Slot s = _slots[i];
                if (s == null || s.anim == null || s.anim.clip == null) continue;
                s.anim.Update(dt);
                string cur = s.anim.clip.name;
                if (cur == Anim.Intro && s.anim.time >= _introSkip)
                {
                    // 入场动作结束 → 平滑过渡到待机
                    s.anim.Play(Anim.Get(s.idleClip), 0.4f, false);
                    continue;
                }
                if (s.anim.finished)
                {
                    s.returnTimer = 0.25f;
                }
                if (s.returnTimer >= 0f)
                {
                    s.returnTimer -= dt;
                    if (s.returnTimer < 0f)
                    {
                        s.anim.Play(Anim.Get(s.idleClip), 0.45f, false);
                    }
                }
                else if (cur == s.idleClip)
                {
                    s.extraTimer -= dt;
                    if (s.extraTimer <= 0f)
                    {
                        s.extraTimer = 9f + (float)UnityEngine.Random.Range(0, 5);
                        string next = s.extraClip;
                        if (s.idleSet == AnimSets.Empty)
                        {
                            s.emptyCycle = (s.emptyCycle + 1) % 3;
                            next = s.emptyCycle == 0 ? Anim.IdleEmptyB : (s.emptyCycle == 1 ? Anim.IdleEmptyC : Anim.IdleEmptyB);
                        }
                        Clip c = Anim.Get(next);
                        if (c != null) s.anim.Play(c, 0.4f, true);
                    }
                }
            }
        }

        private void Render()
        {
            _r.Begin();
            M4[] world = new M4[J.Count];
            float[] pose = PoseUtil.New();
            int partBase = 0;
            for (int i = 0; i < _slotCount; i++)
            {
                Slot s = _slots[i];
                if (s == null || s.def == null || s.anim == null || s.anim.clip == null) continue;
                float[] p = s.anim.Current();
                PoseUtil.Copy(p, pose);
                // 世界摆位：根位移 + 朝向
                pose[PoseUtil.RootBase] += s.worldPos.x;
                pose[PoseUtil.RootBase + 1] += s.worldPos.y;
                pose[PoseUtil.RootBase + 2] += s.worldPos.z;
                pose[J.Root * 3 + 1] += s.yaw;
                SkelPose.World(s.def.skel, pose, world);
                _r.DrawModel(s.def, world, partBase);
                partBase += s.def.parts.Count + 1;
            }
            _r.Resolve(0x241a17, 0.03f);
            int n = texW * texH;
            for (int y = 0; y < texH; y++)
            {
                int src = y * texW;
                int dst = (texH - 1 - y) * texW;
                for (int x = 0; x < texW; x++)
                {
                    int c = _r.Out[src + x];
                    int a = (c >> 24) & 255;
                    _pixels[dst + x] = new Color32((byte)((c >> 16) & 255), (byte)((c >> 8) & 255), (byte)(c & 255), (byte)a);
                }
            }
            _tex.SetPixels32(_pixels);
            _tex.Apply(false);
        }

        /// <summary>立即重绘一帧（切换外观时用）。</summary>
        public void ForceRender()
        {
            if (_r == null) return;
            Render();
        }
    }
}