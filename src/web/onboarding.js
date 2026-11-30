import { t } from './i18n.js';

export const ONBOARDING_STEPS = ['goal', 'input', 'mapping', 'axes', 'device', 'diagnostics', 'ready'];
const GOALS = ['osc', 'script', 'manual', 'protocol'];
const STATUSES = ['new', 'active', 'dismissed', 'complete'];

export function onboardingScenes(platform = {}) {
  const supports = mode => !platform.inputModes || platform.inputModes.includes(mode);
  return [
    ...(platform.supportsListeners !== false && supports('osc') ? [{ id: 'osc', title: t('VRChat / SPS 联动'), description: t('接收 Avatar 参数，用预设映射到设备动作。'), destination: 'osc' }] : []),
    ...(supports('script') ? [{ id: 'script', title: t('播放 funscript'), description: t('载入动作脚本，选择设备并控制播放。'), destination: 'script' }] : []),
    ...(supports('manual') ? [{ id: 'manual', title: t('手动控制设备'), description: t('从 L0 主轴开始，按设备能力选择更多动作轴。'), destination: 'manual' }] : []),
    ...(platform.supportsListeners !== false && supports('protocol') ? [{ id: 'protocol', title: t('网站与软件联动'), description: t('把网站或软件的设备控制转发到实际输出。'), destination: 'protocol-settings' }] : []),
  ];
}

export function sanitizeOnboarding(raw) {
  return { status: STATUSES.includes(raw?.status) ? raw.status : 'new',
    goal: GOALS.includes(raw?.goal) ? raw.goal : null,
    step: ONBOARDING_STEPS.includes(raw?.step) ? raw.step : 'goal' };
}

export function onboardingStorageKey(kind = 'remote', pathname = '/') {
  // Origin isolates service instances; path separates hosted browser workbenches.
  // Query strings and pairing tokens never enter a preference key.
  return `sensa.onboarding.v1:${kind === 'local' ? 'local' : 'remote'}:${String(pathname).split(/[?#]/)[0] || '/'}`;
}

export function loadOnboarding(kind, pathname, storage) {
  try { return sanitizeOnboarding(JSON.parse((storage || globalThis.localStorage).getItem(onboardingStorageKey(kind, pathname)) || 'null')); }
  catch { return sanitizeOnboarding(null); }
}

export function saveOnboarding(state, kind, pathname, storage) {
  try { (storage || globalThis.localStorage).setItem(onboardingStorageKey(kind, pathname), JSON.stringify(sanitizeOnboarding(state))); return true; }
  catch { return false; }
}

export function onboardingReducer(state, action) {
  const current = sanitizeOnboarding(state);
  if (action.type === 'start') return { ...current, status: 'active', step: current.status === 'complete' ? 'goal' : current.step };
  if (action.type === 'dismiss') return { ...current, status: 'dismissed' };
  if (action.type === 'complete') return { ...current, status: 'complete', step: 'ready' };
  if (action.type === 'goal' && GOALS.includes(action.goal)) return { ...current, goal: action.goal, step: current.goal === action.goal ? current.step : 'goal' };
  if (action.type === 'step' && ONBOARDING_STEPS.includes(action.step)) return { ...current, step: action.step };
  return current;
}

export function guideInputPrepared(goal, { mode, scriptLoaded = false, listening = false, protocolInputs = [] } = {}) {
  if (mode !== goal) return false;
  if (goal === 'manual') return true;
  if (goal === 'script') return scriptLoaded;
  if (goal === 'osc') return listening;
  if (goal === 'protocol') return protocolInputs.some(input => input.enabled && input.listening && input.connected);
  return false;
}

export function onboardingInstructions(step, goal, hasMappings = false) {
  const instructions = {
    manual: [
      t("先在“输入”页选择手动，检查 L0 主轴的目标值。"),
      t("振动或旋转设备可展开“更多动作轴”，选择对应通道；先使用较小的目标值。"),
      t("确认当前输入方式为手动；准备期间保持顶部“输入启用”关闭。"),
    ],
    script: [
      t("在“输入 → 脚本”载入 funscript，确认文件已显示在播放器中。"),
      t("检查脚本的目标轴、时间线和播放位置，确认与设备通道对应。"),
      t("点击“应用输入方式”切换到脚本；播放与输入启用分别控制。"),
    ],
    osc: [
      t("在接收设置中勾选“启用 OSC”，核对监听地址和端口；如果改过，点“保存 OSC 设置”。"),
      t("点“应用输入方式”切换到 OSC，保持顶部“输入启用”关闭。看到“监听中”后，点“查看收到的参数”。"),
      t("在 VRChat 做一次动作，在“输入 → OSC → 参数”找到数值跟着变化的参数路径，点该行的“映射”。列表为空就检查 VRChat 的 OSC 开关、发送地址和端口。"),
    ],
    protocol: [
      t("在“输入 → 协议”添加协议来源，填写监听地址、端口和设备能力。"),
      t("保存来源后，让网站或软件连接这个地址，确认来源已监听且客户端已连接。"),
      t("应用协议输入方式；连接成功不会自动启用输入。"),
    ],
    oscMapping: [
      hasMappings ? t("已有映射时，点“编辑轴映射”继续，不用再追加示例。") : t("第一次设置，点“追加 L0 示例”。在“轴映射”里，把“参数路径”的 Depth 换成刚才看到的路径，“目标轴”保留 L0（主轴）。"),
      t("再做一次动作，看“实时输入”和“预估位置”是否跟着变。显示“未命中”时，先核对参数路径，不要靠启动设备来试。"),
      t("预览符合预期，点“保存更改”，再点“继续到轴配置”。直接映射不需要计算信号。"),
    ],
    mapping: [
      t("手动、脚本和协议输入可以直接提供动作轴。已有所需轴时，点击“下一步”继续。"),
      t("只有要平滑读数或合并多个来源时，才需要“计算信号”。"),
      t("在轴映射行选择目标轴，检查范围和方向，然后保存更改。"),
    ],
    axes: [
      t("TCode 设备需要轴配置；其他输出可以跳过这一步。"),
      t("点击“新增轴配置”，只用主轴时可选择“仅 L0 主轴”，再点“应用预设”查看行程。"),
      t("检查启用的轴、行程、方向与速度后保存；随后在 TCode 输出中选择这套轴配置。"),
    ],
    device: [
      t("还没有连接设备？可以先用 3D 模拟器试六个轴，再回来配置实际输出。"),
      t("连接实机时，在“输出”选择连接方式并点“添加输出”。填写地址或串口，TCode 设备还要选择轴配置。"),
      t("保存后，在对应设备卡片查看状态和已保存的连接。要更改地址或信号来源，点卡片上的“配置”。"),
    ],
    diagnostics: [
      t("诊断页默认展开日志，可直接查看最近的连接、输入和输出消息。"),
      t("先查看警告或错误，再按分类、关键词或轴筛选，结合发生时间定位问题。"),
      t("日志为空时先检查筛选条件；有连接错误时返回“输出”修正设置，再重新连接。"),
    ],
  };
  return instructions[step === 'input' ? goal : step === 'mapping' && goal === 'osc' ? 'oscMapping' : step] || [];
}
