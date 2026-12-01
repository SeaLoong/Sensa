# Sensa Avatar lab

**English** | [简体中文](README.zh-CN.md)

A local, device-free authoring harness for independent SPS, PB, Contact and rendering checks. Use `Assets/SensaAvatarLab/Generated/FullFlow.unity` for the integrated fixture, or the [capability scenes](CAPABILITIES.en.md) to isolate a subsystem. These are test assets, not a minimal daily Avatar or proof of uploaded-client behavior.

[Parameter diagrams](https://sealoong.github.io/Sensa/parameter-geometry.html) explain the geometry without an Avatar or device. The repository and desktop ZIP retain the offline HTML page.

## Install into your own project

1. Prepare an **Avatars** project with its SDK-supported Unity version, official VRCFury, Modular Avatar/NDMF and shaders required by your licensed models.
2. The fixture templates expect `Assets/Amatousagi/Chocolat/Chocolat.prefab` and `Assets/SeaLoong/SPS_Lollipop/SPS_Lollipop.prefab`. Import your own licensed copies; they are not distributed here.
3. Close Unity and run from the Sensa checkout:

```shell
python -X utf8 scripts/install-avatar-lab.py "<Avatar project>" --tests
```

4. Reopen and use **Tools → Sensa Avatar Lab → Create authoring scenes**. Existing scenes and locally edited managed source are protected, rather than silently overwritten.

Source templates live under `tools/unity-avatar-lab/Editor`; installed source and generated assets live under `Assets/SensaAvatarLab`. Keep the project local; never push licensed models, textures, logs or credentials to Sensa. Tools do not upload.

## Language and menus

Editor tools choose language automatically from Editor UI, then OS when unavailable, with unsupported languages falling back to English. Explicit English/简体中文 preferences persist locally. See the available Sensa language control in the installed Editor UI.

Editor menu paths remain stable English IDs for automation. Generated Avatar menus and baked visible labels use authoring/build-time language; changing the preference does not translate an already uploaded Avatar separately per wearer. User object/instance names and parameter IDs stay unchanged.

## Choose the fixture

| Scene | Purpose |
| --- | --- |
| PresetBench/PresetBench.unity | **Create preset axis bench** (Avatars and Base SDK 3.10.6+). Wear it for [case 08](../unity-world-lab/CAPABILITIES.en.md#case-08-axis-checks). The shared Root XYZ menu moves both trackers, the frame receives Contact and Pose, and the ball is a grabbable PhysBone. |
| Generated/FullFlow.unity | [Integrated interaction route](FULL-FLOW.en.md) and the same Preset bench menu, chest frame, depth scale and right-hand peer probe. Upgrade an existing scene with **Install preset bench in FullFlow**. |
| Generated/Exclusive.unity | One selected measurement target, initially Off |
| Generated/Dedicated.unity | Simultaneous independent measurements; select an exact source in Sensa |
| Capabilities/* | Contact, PB, SPS and shader isolation |
| Capabilities/QuickStart.unity | Hidden synthetic transport fixture, not product onboarding |

Use **Preset bench → Depth / L0** to check the synchronized Float in any world. The ball below the chest scale follows the dial. The five ticks mark 0%, 25%, 50%, 75% and 100%, with the tallest at 100%. Stop at halfway, check the ball against the middle tick on both clients and compare the wearer's OSC `Depth` reading (approximately 0.5). Have a second player join at 75%, then return the dial to zero. Run **Create preset axis bench** to update an existing scene.

For a two-player check, both players wear PresetBench and turn off EXTRA MARKERS in the world. The sender turns on **Preset bench → Partner probe (R)**. The receiver should see the probe on the sender's right hand. Align its middle band with the receiver's chest frame, tip inward. On the receiver's Sensa instance, watch `MyContact_SenderType` (2 for another avatar) and `Sensa/Pose/v1/Main/Others/**`. Switch off the probe and check that it disappears for the receiver and SenderType returns to zero. Also have an observer join while the probe is on.

Native SPS activation, the SPS OSC toggle, measurement selection, prop visibility and desktop input are separate. The lollipop and synthetic shader start off. Gesture Manager, when installed, is an optional preview aid and does not replace real client grabbing or OSC.

## Checks and boundaries

Package EditMode tests cover geometry, parameters, selection and authoring behavior. SDK preprocessing works on clones; explicit **Build … with SDK (no upload)** commands create local bundles. Reports in `Validation/` and bundles in `Builds/` are revision-specific evidence, not automatically current results.

Release CI runs units, browser E2E and isolated native smoke. Avatar Unity/EditMode/PlayMode and private-client checks remain separate. Keep input off and outputs empty before every route change. No tool connects hardware or uploads automatically.

[FullFlow](FULL-FLOW.en.md) · [Capability matrix](CAPABILITIES.en.md) · [Unity package](../../unity/top.sealoong.sensa/README.md)
