import React from 'react';
import { Badge, Disclosure } from './ui.tsx';
import { buildOutputSummary, OUTPUT_TYPE_BY_VALUE } from './configuration.js';
import { computedInputOptions } from './computed-signals.js';
import { isSignalOutputType } from './signal-outputs.js';
import { t } from './i18n.js';

export function formatSavedBindingSource(binding, savedComputations = []) {
  const source = binding.source || {};
  const mode = source.sourceMode || 'Direct';
  const kind = computedInputOptions().find(option => option.value === mode)?.label || mode;
  const saved = mode === 'Computed' ? savedComputations.find(signal => signal.id === source.oscPath) : null;
  const value = mode === 'Constant' ? String(source.value ?? 0)
    : saved?.name ? `${saved.name} (${saved.id})` : source.oscPath || '—';
  return `${kind} · ${value}`;
}

export default function OutputIdentity({ output, state, availability, profile, savedComputations }) {
  const unavailable = availability?.available === false;
  const type = OUTPUT_TYPE_BY_VALUE()[output.type] || { label: output.type };
  const bindings = output.signal?.bindings || [];
  return (
    <div className="output-identity">
      <header className="section__header">
        <h3>{output.name}</h3>
        <Badge tone={unavailable ? 'warning' : !output.enabled ? 'default' : state.connected ? 'success' : 'warning'}>
          {unavailable ? t('当前不可用') : !output.enabled ? t('已禁用') : state.connected ? t('已连接') : t('未连接')}
        </Badge>
      </header>
      <p className="mono caption wrap" data-testid={output.type === 'TCodeSerial' ? 'serial-target' : undefined}>{buildOutputSummary(output)}</p>
      <p className="caption muted">
        {type.label}
        {profile ? ` · ${profile.name}` : ''}
      </p>
      {unavailable && <p className="caption muted" data-testid="output-unavailable-reason">{availability.reason}</p>}
      {bindings.length ? <Disclosure className="saved-output-bindings" title={t('{0} 条独立连接', [bindings.length])}>
        <ul className="saved-output-bindings__list">{bindings.map(binding => <li key={binding.id}>
          <strong>{binding.name || binding.id}</strong>
          <span>{formatSavedBindingSource(binding, savedComputations)} → <code>{binding.address}</code></span>
        </li>)}</ul>
      </Disclosure> : <p className="caption muted">{isSignalOutputType(output.type) ? t('{0} 条独立连接', [0]) : t('使用当前动作目标')}</p>}
    </div>
  );
}
