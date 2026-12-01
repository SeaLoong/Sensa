using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using nadena.dev.modular_avatar.core;
using UnityBox.Sensa;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using VRC.Dynamics;
using VRC.SDK3.Avatars.Components;
using VRC.SDK3.Avatars.ScriptableObjects;
using VRC.SDK3.Dynamics.Contact.Components;
using VRC.SDK3.Dynamics.PhysBone.Components;

namespace SensaAvatarLab
{
    public static class PresetBench
    {
        const string Folder = "Assets/SensaAvatarLab/PresetBench";
        public const string Scene = Folder + "/PresetBench.unity";
        const string Step = "Sensa/Lab/RootStep";
        const string Partner = "Sensa/Lab/PartnerProbe";
        const string PartnerName = "Partner probe";
        const string DepthGauge = "Depth gauge";
        const float GaugeHalfWidth = .06f;
        static Vector3 PointerPosition(float depth) => new Vector3(Mathf.Lerp(-GaugeHalfWidth, GaugeHalfWidth, depth), -.009f, .006f);
        const string Reports = "SenderType,SenderLocalPosition,SenderVelocity,PointSeparation,ProximitySpeed";
        static readonly string[] ContactFields = { "MyContact", "MyContact_SenderType", "MyContact_SenderLocalPositionX",
            "MyContact_SenderLocalPositionY", "MyContact_SenderLocalPositionZ", "MyContact_SenderVelocityX",
            "MyContact_SenderVelocityY", "MyContact_SenderVelocityZ", "MyContact_SenderVelocityMagnitude",
            "MyContact_PointSeparation", "MyContact_ProximitySpeed" };
        static readonly Vector3[] Steps = { Vector3.zero, Vector3.up, Vector3.down, Vector3.forward,
            Vector3.back, Vector3.right, Vector3.left };
        static readonly string[] StepNames = { "Center", "Y+  L0", "Y-  L0", "Z+  L1", "Z-  L1", "X+  L2", "X-  L2" };

        static Transform Node(Transform parent, string name, Vector3 position)
        {
            var node = SensaSensorUtility.Child(parent, name);
            node.localPosition = position;
            return node;
        }

        static Transform Visual(Transform parent, string name, PrimitiveType shape, Vector3 offset, Vector3 size)
        {
            var node = GameObject.CreatePrimitive(shape);
            node.name = name;
            node.transform.SetParent(parent, false);
            node.transform.localPosition = offset;
            node.transform.localScale = size;
            UnityEngine.Object.DestroyImmediate(node.GetComponent<Collider>());
            return node.transform;
        }

        static VRCExpressionsMenu Menu(string name)
        {
            var menu = ScriptableObject.CreateInstance<VRCExpressionsMenu>();
            AssetDatabase.CreateAsset(menu, Folder + "/" + name + ".asset");
            return menu;
        }

        static void Submenu(VRCExpressionsMenu parent, string label, VRCExpressionsMenu child)
        {
            parent.controls.Add(new VRCExpressionsMenu.Control { name = label, type = VRCExpressionsMenu.Control.ControlType.SubMenu, subMenu = child });
        }

        [MenuItem("Tools/Sensa Avatar Lab/Create preset axis bench")]
        public static void Create()
        {
            AvatarLab.PrepareTests();
            if (File.Exists(Scene))
            {
                var existing = EditorSceneManager.OpenScene(Scene);
                var descriptor = existing.GetRootGameObjects().Single(g => g.GetComponent<VRCAvatarDescriptor>() != null);
                bool addedProbe = AddPartnerProbe(descriptor);
                bool addedGauge = AddDepthGauge(descriptor);
                if (addedProbe || addedGauge)
                {
                    AssetDatabase.SaveAssets();
                    if (!EditorSceneManager.SaveScene(existing)) throw new IOException("Could not save " + Scene);
                }
                return;
            }
            var advanced = typeof(VRCContactReceiver).GetField("advancedParameters");
            if (advanced == null || !advanced.FieldType.IsEnum)
                throw new InvalidOperationException("PresetBench requires matching VRChat Avatars and Base SDK 3.10.6 or newer.");
            var flags = Enum.Parse(advanced.FieldType, Reports);
            Directory.CreateDirectory(Folder);
            AssetDatabase.Refresh();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            var model = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Amatousagi/Chocolat/Chocolat.prefab");
            if (model == null) throw new InvalidOperationException("Import the lab's Chocolat model first.");
            var avatar = (GameObject)PrefabUtility.InstantiatePrefab(model);
            avatar.name = "Sensa PresetBench";
            avatar.GetComponent<VRC.Core.PipelineManager>().blueprintId = "";
            var bench = Node(avatar.transform, "Preset bench", Vector3.zero);
            var dock = Node(bench, "Main", new Vector3(0, 1, .36f));
            // Face inward so a plug approaching the front of the wearer travels along socket +Z.
            dock.localRotation = Quaternion.Euler(0, 180, 0);
            for (int i = 0; i < 4; i++)
            {
                bool vertical = i < 2;
                float side = i % 2 == 0 ? -.045f : .045f;
                Visual(dock, "Entry edge " + i, PrimitiveType.Cube, vertical ? Vector3.right * side : Vector3.up * side,
                    vertical ? new Vector3(.005f, .095f, .005f) : new Vector3(.095f, .005f, .005f));
            }
            var profile = ScriptableObject.CreateInstance<SensaPoseProfile>();
            profile.channel = "LabPair";
            AssetDatabase.CreateAsset(profile, Folder + "/LabPair.asset");
            dock.gameObject.AddComponent<SensaPoseSocket>().profile = profile;
            var contact = dock.gameObject.AddComponent<VRCContactReceiver>();
            contact.parameter = "MyContact";
            contact.radius = .21f;
            contact.receiverType = ContactReceiver.ReceiverType.Proximity;
            contact.localOnly = true;
            contact.allowSelf = false;
            contact.allowOthers = true;
            contact.collisionTags = new List<string> { "SensaLabContact" };
            advanced.SetValue(contact, flags);

            var target = Node(bench, "Root target", Vector3.up);
            // A visible witness in front of the model follows the same translation as its internal target.
            Visual(target, "Root witness", PrimitiveType.Cube, new Vector3(.22f, 0, .34f), Vector3.one * .025f);
            bench.gameObject.AddComponent<SensaFixedRootProbe>().target = target;
            bench.gameObject.AddComponent<SensaContactRootProbe>().target = target;
            var handle = Node(bench, "Stretch handle", new Vector3(-.22f, 1, .28f));
            var joint = Node(handle, "Joint", Vector3.forward * .06f);
            var grip = Node(joint, "Grip", Vector3.forward * .06f);
            var pb = handle.gameObject.AddComponent<VRCPhysBone>();
            pb.rootTransform = handle;
            pb.parameter = "MyPB";
            pb.radius = .03f;
            pb.pull = .2f;
            pb.maxStretch = .5f;
            pb.grabMovement = 1;
            pb.allowGrabbing = VRCPhysBoneBase.AdvancedBool.True;
            pb.allowCollision = pb.allowPosing = VRCPhysBoneBase.AdvancedBool.False;
            pb.ignoreTransforms.Add(Visual(grip, "Grab ball", PrimitiveType.Sphere, Vector3.zero, Vector3.one * .045f));

            var fx = AnimatorController.CreateAnimatorControllerAtPath(Folder + "/Bench.controller");
            void Declare(string name, ParameterSyncType type, bool sync = false)
            {
                SensaSensorUtility.Parameter(bench.gameObject, name, type, sync);
                fx.AddParameter(name, type == ParameterSyncType.Float ? AnimatorControllerParameterType.Float :
                    type == ParameterSyncType.Int ? AnimatorControllerParameterType.Int : AnimatorControllerParameterType.Bool);
            }
            foreach (var field in ContactFields) Declare(field, field == "MyContact_SenderType" ? ParameterSyncType.Int : ParameterSyncType.Float);
            Declare("MyPB_Stretch", ParameterSyncType.Float);
            Declare("MyPB_IsGrabbed", ParameterSyncType.Bool);
            Declare(Step, ParameterSyncType.Int, true);
            Declare("Depth", ParameterSyncType.Float, true);
            var machine = fx.layers[0].stateMachine;
            var installer = Menu("Installer");
            var controls = Menu("Preset controls");
            var steps = Menu("Root steps");
            Submenu(installer, "Preset bench", controls);
            Submenu(controls, "Root XYZ", steps);
            controls.controls.Add(new VRCExpressionsMenu.Control { name = "Depth / L0", type = VRCExpressionsMenu.Control.ControlType.RadialPuppet,
                subParameters = new[] { new VRCExpressionsMenu.Control.Parameter { name = "Depth" } } });
            for (int i = 0; i < Steps.Length; i++)
            {
                var clip = new AnimationClip { name = StepNames[i] };
                var point = Vector3.up + Steps[i] * .10f;
                string path = AnimationUtility.CalculateTransformPath(target, avatar.transform);
                for (int axis = 0; axis < 3; axis++)
                    clip.SetCurve(path, typeof(Transform), "localPosition." + "xyz"[axis], AnimationCurve.Constant(0, 1, point[axis]));
                AssetDatabase.AddObjectToAsset(clip, fx);
                var state = machine.AddState(clip.name);
                state.motion = clip;
                state.writeDefaultValues = false;
                if (i == 0) machine.defaultState = state;
                var transition = machine.AddAnyStateTransition(state);
                transition.AddCondition(AnimatorConditionMode.Equals, i, Step);
                transition.canTransitionToSelf = false;
                transition.hasExitTime = false;
                transition.hasFixedDuration = true;
                transition.duration = .6f;
                steps.controls.Add(new VRCExpressionsMenu.Control { name = StepNames[i], type = VRCExpressionsMenu.Control.ControlType.Toggle,
                    parameter = new VRCExpressionsMenu.Control.Parameter { name = Step }, value = i });
            }
            var merge = bench.gameObject.AddComponent<ModularAvatarMergeAnimator>();
            merge.animator = fx;
            merge.layerType = VRCAvatarDescriptor.AnimLayerType.FX;
            merge.pathMode = MergeAnimatorPathMode.Absolute;
            bench.gameObject.AddComponent<ModularAvatarMenuInstaller>().menuToAppend = installer;
            AddPartnerProbe(avatar);
            AddDepthGauge(avatar);
            foreach (var asset in new UnityEngine.Object[] { fx, installer, controls, steps }) EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets();
            if (!EditorSceneManager.SaveScene(scene, Scene)) throw new IOException("Could not save " + Scene);
        }

        [MenuItem("Tools/Sensa Avatar Lab/Install preset bench in FullFlow")]
        public static void InstallInFullFlow()
        {
            Create();
            var scene = EditorSceneManager.OpenScene(FullFlowAvatar.Scene);
            var avatar = scene.GetRootGameObjects().Single(g => g.GetComponent<VRCAvatarDescriptor>() != null);
            var hand = avatar.GetComponent<Animator>().GetBoneTransform(HumanBodyBones.RightHand);
            var bench = avatar.transform.Find("Preset bench");
            var probe = hand.Find(PartnerName);
            if (bench != null && probe != null) return;
            var sourceScene = EditorSceneManager.OpenScene(Scene, OpenSceneMode.Additive);
            try
            {
                var source = sourceScene.GetRootGameObjects().Single(g => g.GetComponent<VRCAvatarDescriptor>() != null);
                if (bench == null) CopyFixture(source.transform.Find("Preset bench"), avatar.transform);
                if (probe == null) CopyFixture(source.GetComponent<Animator>().GetBoneTransform(HumanBodyBones.RightHand).Find(PartnerName), hand);
                if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save " + FullFlowAvatar.Scene);
            }
            finally { EditorSceneManager.CloseScene(sourceScene, true); }
        }

        static void CopyFixture(Transform source, Transform parent)
        {
            var fixture = UnityEngine.Object.Instantiate(source.gameObject, parent, false);
            fixture.name = source.name;
        }

        static bool AddDepthGauge(GameObject avatar)
        {
            var bench = avatar.transform.Find("Preset bench");
            var gauge = bench.Find(DepthGauge);
            bool added = gauge == null;
            if (added)
            {
                gauge = Node(bench, DepthGauge, new Vector3(0, 1.12f, .36f));
                Visual(gauge, "Scale", PrimitiveType.Cube, Vector3.zero, new Vector3(2 * GaugeHalfWidth, .004f, .004f));
                for (int i = 0; i < 5; i++)
                {
                    float x = Mathf.Lerp(-GaugeHalfWidth, GaugeHalfWidth, i / 4f);
                    float height = i == 4 ? .020f : i % 2 == 0 ? .014f : .008f;
                    Visual(gauge, "Tick " + i, PrimitiveType.Cube, new Vector3(x, height / 2, 0), new Vector3(.004f, height, .004f));
                }
                Visual(gauge, "Pointer", PrimitiveType.Sphere, PointerPosition(0), Vector3.one * .015f);
            }
            var fx = AssetDatabase.LoadAssetAtPath<AnimatorController>(Folder + "/Bench.controller");
            if (fx.layers.Any(l => l.name == DepthGauge)) return added;
            fx.AddLayer(DepthGauge);
            var layers = fx.layers;
            var layer = layers[layers.Length - 1];
            layer.defaultWeight = 1;
            fx.layers = layers;
            var tree = new BlendTree { name = DepthGauge, blendType = BlendTreeType.Simple1D, blendParameter = "Depth", useAutomaticThresholds = false };
            AssetDatabase.AddObjectToAsset(tree, fx);
            string path = AnimationUtility.CalculateTransformPath(gauge.Find("Pointer"), avatar.transform);
            for (int i = 0; i <= 1; i++)
            {
                var clip = new AnimationClip { name = "Depth " + (100 * i) + "%" };
                var position = PointerPosition(i);
                for (int axis = 0; axis < 3; axis++)
                    clip.SetCurve(path, typeof(Transform), "localPosition." + "xyz"[axis], AnimationCurve.Constant(0, 1, position[axis]));
                AssetDatabase.AddObjectToAsset(clip, fx);
                tree.AddChild(clip, i);
            }
            var state = layer.stateMachine.AddState(DepthGauge);
            state.motion = tree;
            state.writeDefaultValues = false;
            layer.stateMachine.defaultState = state;
            EditorUtility.SetDirty(fx);
            return true;
        }

        static bool AddPartnerProbe(GameObject avatar)
        {
            var animator = avatar.GetComponent<Animator>();
            var hand = animator.GetBoneTransform(HumanBodyBones.RightHand);
            if (hand == null) throw new InvalidOperationException("PresetBench requires a humanoid right hand.");
            if (hand.Find(PartnerName) != null) return false;
            var bench = avatar.transform.Find("Preset bench");
            var menu = AssetDatabase.LoadAssetAtPath<VRCExpressionsMenu>(Folder + "/Preset controls.asset");
            var fx = AssetDatabase.LoadAssetAtPath<AnimatorController>(Folder + "/Bench.controller");
            var profile = bench.Find("Main").GetComponent<SensaPoseSocket>().profile;
            var finger = animator.GetBoneTransform(HumanBodyBones.RightMiddleProximal);
            var probe = Node(hand, PartnerName, Vector3.zero);
            if (finger != null)
            {
                probe.position = finger.position;
                probe.rotation = Quaternion.FromToRotation(Vector3.forward, (finger.position - hand.position).normalized);
            }
            var pose = probe.gameObject.AddComponent<SensaPosePlug>();
            pose.profile = profile;
            pose.rootMarker = probe;
            pose.tipMarker = Node(probe, "Tip", Vector3.forward * .20f);
            pose.sideMarker = Node(probe, "Side", Vector3.right * .03f);
            var tip = pose.tipMarker.gameObject.AddComponent<VRCContactSender>();
            tip.radius = SensaPoseProtocol.MarkerRadius;
            tip.localOnly = false;
            tip.collisionTags = new List<string> { "SensaLabContact" };
            Visual(probe, "Shaft", PrimitiveType.Cube, Vector3.forward * .10f, new Vector3(.012f, .012f, .20f));
            Visual(probe, "Center band", PrimitiveType.Cube, Vector3.forward * .10f, new Vector3(.025f, .025f, .008f));
            Visual(pose.sideMarker, "Roll reference", PrimitiveType.Sphere, Vector3.zero, Vector3.one * .015f);
            probe.gameObject.SetActive(false);

            SensaSensorUtility.Parameter(bench.gameObject, Partner, ParameterSyncType.Bool, true);
            fx.AddParameter(Partner, AnimatorControllerParameterType.Bool);
            fx.AddLayer(PartnerName);
            var layers = fx.layers;
            var layer = layers[layers.Length - 1];
            layer.defaultWeight = 1;
            fx.layers = layers;
            for (int i = 0; i < 2; i++)
            {
                var clip = new AnimationClip { name = i == 0 ? "Partner probe off" : "Partner probe on" };
                clip.SetCurve(AnimationUtility.CalculateTransformPath(probe, avatar.transform), typeof(GameObject),
                    "m_IsActive", AnimationCurve.Constant(0, 1, i));
                AssetDatabase.AddObjectToAsset(clip, fx);
                var state = layer.stateMachine.AddState(clip.name);
                state.motion = clip;
                state.writeDefaultValues = false;
                if (i == 0) layer.stateMachine.defaultState = state;
                var transition = layer.stateMachine.AddAnyStateTransition(state);
                transition.hasExitTime = false;
                transition.duration = 0;
                transition.canTransitionToSelf = false;
                transition.AddCondition(i == 0 ? AnimatorConditionMode.IfNot : AnimatorConditionMode.If, 0, Partner);
            }
            menu.controls.Add(new VRCExpressionsMenu.Control { name = "Partner probe (R)", type = VRCExpressionsMenu.Control.ControlType.Toggle,
                parameter = new VRCExpressionsMenu.Control.Parameter { name = Partner }, value = 1 });
            EditorUtility.SetDirty(menu);
            EditorUtility.SetDirty(fx);
            return true;
        }

        static IEnumerable<VRCExpressionsMenu.Control> Controls(VRCExpressionsMenu menu, HashSet<VRCExpressionsMenu> visited)
        {
            if (menu == null || !visited.Add(menu)) yield break;
            foreach (var control in menu.controls)
            {
                yield return control;
                foreach (var child in Controls(control.subMenu, visited)) yield return child;
            }
        }

        // Sample the serialized authoring clips on a fresh hierarchy, including all zero-valued axes.
        static void ValidateSteps()
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(Folder + "/Bench.controller");
            var scene = EditorSceneManager.OpenScene(Scene);
            var avatar = scene.GetRootGameObjects().Single(g => g.GetComponent<VRCAvatarDescriptor>() != null);
            var probe = avatar.GetComponentInChildren<SensaFixedRootProbe>();
            if (probe.target != avatar.GetComponentInChildren<SensaContactRootProbe>().target)
                throw new InvalidOperationException("The two root trackers must follow the same target.");
            string path = AnimationUtility.CalculateTransformPath(probe.target.transform, avatar.transform);
            var helper = new GameObject("Sample root steps");
            try
            {
                var target = helper.transform;
                foreach (string part in path.Split('/')) target = Node(target, part, Vector3.zero);
                var machine = controller.layers[0].stateMachine;
                for (int i = 0; i < Steps.Length; i++)
                {
                    var transition = machine.anyStateTransitions.Single(t => t.conditions.Any(c =>
                        c.parameter == Step && c.mode == AnimatorConditionMode.Equals && c.threshold == i));
                    target.localPosition = Vector3.one * 9;
                    ((AnimationClip)transition.destinationState.motion).SampleAnimation(helper, 0);
                    if (Vector3.Distance(target.localPosition, Vector3.up + .10f * Steps[i]) > .00001f)
                        throw new InvalidOperationException("Incorrect root step: " + StepNames[i]);
                }
            }
            finally { UnityEngine.Object.DestroyImmediate(helper); }
        }

        static void CheckSharedControls(GameObject avatar, RuntimeAnimatorController fx, bool isLocal)
        {
            var clone = UnityEngine.Object.Instantiate(avatar);
            try
            {
                clone.SetActive(true);
                var animator = clone.GetComponent<Animator>();
                animator.runtimeAnimatorController = fx;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                animator.Rebind();
                var probe = animator.GetBoneTransform(HumanBodyBones.RightHand).Find(PartnerName);
                var rootTarget = clone.transform.Find("Preset bench/Root target");
                if (rootTarget == null) throw new InvalidOperationException("Built avatar is missing the shared root target.");
                var pointer = clone.transform.Find("Preset bench/" + DepthGauge + "/Pointer");
                if (pointer == null) throw new InvalidOperationException("Built avatar is missing the depth pointer.");
                if (animator.parameters.Any(p => p.name == "IsLocal")) animator.SetBool("IsLocal", isLocal);
                // Start at a nonzero value as a joining observer would, then check both directions and endpoints.
                float[] depths = { .75f, 0, .25f, .5f, 1, .75f, .25f, 0 };
                for (int i = 0; i < depths.Length; i++)
                {
                    bool enabled = i % 2 == 0;
                    int step = i % Steps.Length;
                    animator.SetInteger(Step, step);
                    animator.SetFloat("Depth", depths[i]);
                    animator.SetBool(Partner, enabled);
                    animator.Update(.1f);
                    animator.Update(.1f);
                    animator.Update(.65f); // Allow the 0.6 s root-step transition to finish.
                    if (Vector3.Distance(rootTarget.localPosition, Vector3.up + .10f * Steps[step]) > .001f)
                        throw new InvalidOperationException($"Built root step {StepNames[step]} at {rootTarget.localPosition} (IsLocal={isLocal}).");
                    var expected = PointerPosition(depths[i]);
                    if (Vector3.Distance(pointer.localPosition, expected) > .001f || !pointer.gameObject.activeInHierarchy)
                        throw new InvalidOperationException($"Built Depth gauge at {depths[i]}: expected {expected}, got {pointer.localPosition} (IsLocal={isLocal}).");
                    if (probe.gameObject.activeInHierarchy != enabled ||
                        probe.GetComponentsInChildren<VRCContactSender>(true).Count(s => s.isActiveAndEnabled) != (enabled ? 4 : 0))
                        throw new InvalidOperationException("Built FX did not switch the partner probe and its senders together.");
                }
            }
            finally { UnityEngine.Object.DestroyImmediate(clone); }
        }

        [Serializable] class BundleReport
        {
            public int verifiedParameters, rootSteps, poseReceivers, partnerSenders;
            public string avatarsSdk, vrcFury;
            public bool partnerToggleVerified, ownerDepthGaugeVerified, observerDepthGaugeVerified, sharedRootStepsVerified;
            public string[] sharedParameters;
        }

        public static void InspectBundle() => InspectBundle("PresetBench", "preset-bench");
        internal static void InspectFullFlowBundle() => InspectBundle("FullFlow", "full-flow-presets");

        static void InspectBundle(string variant, string reportName)
        {
            ValidateSteps();
            var bundle = AssetBundle.LoadFromFile("Builds/Sensa-Chocolat-" + variant + ".vrca");
            if (bundle == null) throw new IOException("Build " + variant + " first.");
            try
            {
                var avatar = bundle.LoadAllAssets<GameObject>().Single(g => g.GetComponent<VRCAvatarDescriptor>() != null);
                var descriptor = avatar.GetComponent<VRCAvatarDescriptor>();
                var parameters = descriptor.expressionParameters.parameters;
                var receivers = avatar.GetComponentsInChildren<VRCContactReceiver>(true);
                var native = receivers.Single(r => r.parameter == "MyContact");
                var required = ContactFields.Concat(new[] { "MyPB_Stretch", "MyPB_IsGrabbed", "Depth", Step, Partner, "Sensa/SPS/Root/Sample" })
                    .Concat(Enumerable.Range(0, 4).Select(i => "Sensa/SPS/Root/P" + i))
                    .Concat(SensaContactProtocol.PublicLeaves.Select(leaf => "Sensa/Contact/Root/" + leaf))
                    .Concat(SensaPoseProtocol.Markers.SelectMany(marker => Enumerable.Range(0, 8)
                        .Select(i => "Sensa/Pose/v1/Main/Others/" + marker + "/A" + i))).ToArray();
                var helper = new GameObject("Inspect PresetBench FX");
                try
                {
                    var animator = helper.AddComponent<Animator>();
                    animator.runtimeAnimatorController = descriptor.baseAnimationLayers.Single(l => l.type == VRCAvatarDescriptor.AnimLayerType.FX).animatorController;
                    animator.Rebind();
                    var fxNames = new HashSet<string>(animator.parameters.Select(p => p.name));
                    var missing = required.Where(name => !fxNames.Contains(name) || !parameters.Any(p => p.name == name &&
                        p.networkSynced == (name == Step || name == "Depth" || name == Partner))).ToArray();
                    if (missing.Length != 0) throw new InvalidOperationException("Missing FX/expression/sync contract: " + string.Join(", ", missing));
                }
                finally { UnityEngine.Object.DestroyImmediate(helper); }
                var controls = Controls(descriptor.expressionsMenu, new HashSet<VRCExpressionsMenu>()).ToArray();
                if (Enumerable.Range(0, Steps.Length).Any(i => !controls.Any(c => c.type == VRCExpressionsMenu.Control.ControlType.Toggle &&
                    c.parameter?.name == Step && c.value == i)) || !controls.Any(c => c.type == VRCExpressionsMenu.Control.ControlType.RadialPuppet &&
                    c.subParameters.Any(p => p.name == "Depth")))
                    throw new InvalidOperationException("Root steps or Depth dial missing from built expression menu.");
                if (!controls.Any(c => c.type == VRCExpressionsMenu.Control.ControlType.Toggle && c.parameter?.name == Partner && c.value == 1) ||
                    !parameters.Any(p => p.name == Partner && p.networkSynced && !p.saved && p.defaultValue == 0 && p.valueType == VRCExpressionParameters.ValueType.Bool))
                    throw new InvalidOperationException("Partner probe toggle must be shared and initially off.");

                var rightHand = avatar.GetComponent<Animator>().GetBoneTransform(HumanBodyBones.RightHand);
                var rig = rightHand.Find(PartnerName);
                if (rig == null || rig.gameObject.activeSelf) throw new InvalidOperationException("Check the right-hand partner probe's initial state.");
                foreach (var tag in SensaPoseProtocol.Markers.Select(m => SensaPoseProtocol.Tag("LabPair", m)).Concat(new[] { "SensaLabContact" }))
                {
                    var sender = rig.GetComponentsInChildren<VRCContactSender>(true).Single(s => s.collisionTags.Contains(tag));
                    var point = rig.InverseTransformPoint((sender.rootTransform ?? sender.transform).TransformPoint(sender.position));
                    var expected = tag == "SensaLabContact" || tag == SensaPoseProtocol.Tag("LabPair", "Tip") ? Vector3.forward * .20f :
                        tag == SensaPoseProtocol.Tag("LabPair", "Side") ? Vector3.right * .03f : Vector3.zero;
                    if (sender.localOnly || !sender.transform.IsChildOf(rig) || Vector3.Distance(point, expected) > .001f)
                        throw new InvalidOperationException("Check remote sender geometry for " + tag);
                }
                if (!parameters.Any(p => p.name == "Depth" && p.valueType == VRCExpressionParameters.ValueType.Float &&
                    p.networkSynced && !p.saved && p.defaultValue == 0))
                    throw new InvalidOperationException("Depth must be a synchronized Float starting at zero.");
                var fx = descriptor.baseAnimationLayers.Single(l => l.type == VRCAvatarDescriptor.AnimLayerType.FX).animatorController;
                CheckSharedControls(avatar, fx, true);
                CheckSharedControls(avatar, fx, false);
                var field = native.GetType().GetField("advancedParameters");
                if (!native.allowOthers || !native.collisionTags.Contains("SensaLabContact") || !Equals(field.GetValue(native), Enum.Parse(field.FieldType, Reports)) ||
                    !avatar.GetComponentsInChildren<VRCPhysBone>(true).Any(b => b.parameter == "MyPB" && b.maxStretch > 0) ||
                    receivers.Count(r => r.parameter != null && r.parameter.StartsWith("Sensa/Pose/v1/Main/Others/")) != 24)
                    throw new InvalidOperationException("PresetBench native inputs did not survive the SDK build.");
                File.WriteAllText("Validation/sdk-" + reportName + "-contents.json", JsonUtility.ToJson(new BundleReport {
                    avatarsSdk = UnityEditor.PackageManager.PackageInfo.FindForAssetPath("Packages/com.vrchat.avatars/package.json").version,
                    vrcFury = UnityEditor.PackageManager.PackageInfo.FindForAssetPath("Packages/com.vrcfury.vrcfury/package.json").version,
                    verifiedParameters = required.Length, rootSteps = Steps.Length, poseReceivers = 24,
                    partnerSenders = 4, partnerToggleVerified = true, ownerDepthGaugeVerified = true, observerDepthGaugeVerified = true,
                    sharedRootStepsVerified = true, sharedParameters = new[] { Step, "Depth", Partner }
                }, true));
                Debug.Log("SENSA_PRESET_BENCH_VALIDATED " + required.Length + " FX/expression parameters");
            }
            finally { bundle.Unload(true); }
        }
    }
}
