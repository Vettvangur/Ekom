import { UmbChangeEvent } from '@umbraco-cms/backoffice/event';
import type {
  ManifestPropertyEditorUi,
  UmbPropertyEditorConfigCollection,
  UmbPropertyEditorUiElement,
} from '@umbraco-cms/backoffice/property-editor';

type CurrencyValue = CurrencyItem[];

type CurrencyItem = {
  currencyFormat: string;
  currencyValue: string;
  sort: number;
};

export type CurrencyCulture = {
  culture: string;
  code: string;
  currencyName: string;
  cultureName: string;
};

// ISO region followed by the ISO currency .NET's RegionInfo reports for it.
const REGION_CURRENCIES =
  'ADEUR AEAED AFAFN AGXCD AIXCD ALALL AMAMD AOAOA ARARS ASUSD ATEUR AUAUD AWAWG AXEUR AZAZN BABAM BBBBD BDBDT BEEUR BFXOF ' +
  'BGEUR BHBHD BIBIF BJXOF BLEUR BMBMD BNBND BOBOB BQUSD BRBRL BSBSD BTBTN BWBWP BYBYN BZBZD CACAD CCAUD CDCDF CFXAF CGXAF ' +
  'CHCHF CIXOF CKNZD CLCLP CMXAF CNCNY COCOP CRCRC CUCUP CVCVE CWXCG CXAUD CYEUR CZCZK DEEUR DGUSD DJDJF DKDKK DMXCD DODOP ' +
  'DZDZD EAEUR ECUSD EEEUR EGEGP EHMAD ERERN ESEUR ETETB FIEUR FJFJD FKFKP FMUSD FODKK FREUR GAXAF GBGBP GDXCD GEGEL GFEUR ' +
  'GGGBP GHGHS GIGIP GLDKK GMGMD GNGNF GPEUR GQXAF GREUR GSGBP GTGTQ GUUSD GWXOF GYGYD HKHKD HNHNL HREUR HTHTG HUHUF ICEUR ' +
  'IDIDR IEEUR ILILS IMGBP ININR IOUSD IQIQD IRIRR ISISK ITEUR JEGBP JMJMD JOJOD JPJPY KEKES KGKGS KHKHR KIAUD KMKMF KNXCD ' +
  'KPKPW KRKRW KWKWD KYKYD KZKZT LALAK LBLBP LCXCD LICHF LKLKR LRLRD LSZAR LTEUR LUEUR LVEUR LYLYD MAMAD MCEUR MDMDL MEEUR ' +
  'MFEUR MGMGA MHUSD MKMKD MLXOF MMMMK MNMNT MOMOP MPUSD MQEUR MRMRU MSXCD MTEUR MUMUR MVMVR MWMWK MXMXN MYMYR MZMZN NANAD ' +
  'NCXPF NEXOF NFAUD NGNGN NINIO NLEUR NONOK NPNPR NRAUD NUNZD NZNZD OMOMR PAPAB PEPEN PFXPF PGPGK PHPHP PKPKR PLPLN PMEUR ' +
  'PNNZD PRUSD PSILS PTEUR PWUSD PYPYG QAQAR REEUR RORON RSRSD RURUB RWRWF SASAR SBSBD SCSCR SDSDG SESEK SGSGD SHSHP SIEUR ' +
  'SJNOK SKEUR SLSLE SMEUR SNXOF SOSOS SRSRD SSSSP STSTN SVUSD SXXCG SYSYP SZSZL TCUSD TDXAF TGXOF THTHB TJTJS TKNZD TLUSD ' +
  'TMTMT TNTND TOTOP TRTRY TTTTD TVAUD TWTWD TZTZS UAUAH UGUGX UMUSD USUSD UYUYU UZUZS VAEUR VCXCD VEVED VGUSD VIUSD VNVND ' +
  'VUVUV WFXPF WSWST XKEUR YEYER YTEUR ZAZAR ZMZMW ZWZWG';

const SUGGESTED_CULTURES = ['is-IS', 'en-US', 'de-DE', 'en-GB', 'da-DK', 'sv-SE', 'nb-NO', 'pl-PL'];
const MAX_RESULTS = 50;
const PREVIEW_AMOUNT = 12345.678;
const CUSTOM_FORMAT = 'custom';

const regionCurrencies = new Map<string, string>(
  REGION_CURRENCIES.split(' ').map(pair => [pair.slice(0, 2), pair.slice(2)]),
);

let cultureCache: CurrencyCulture[] | undefined;

function displayName(type: 'currency' | 'language' | 'region', code: string): string {
  try {
    return new Intl.DisplayNames(['en'], { type }).of(code) ?? code;
  } catch {
    return code;
  }
}

/** Describes a culture name such as `is-IS`, or returns undefined when it has no known currency. */
export function describeCulture(culture: string): CurrencyCulture | undefined {
  try {
    const locale = new Intl.Locale(culture.trim());
    const code = locale.region == null ? undefined : regionCurrencies.get(locale.region);

    if (code == null || locale.region == null) {
      return undefined;
    }

    return {
      culture: locale.toString(),
      code,
      currencyName: displayName('currency', code),
      cultureName: `${displayName('language', locale.language)} (${displayName('region', locale.region)})`,
    };
  } catch {
    return undefined;
  }
}

/** One culture per region, in the region's most likely language. */
export function knownCultures(): CurrencyCulture[] {
  if (cultureCache != null) {
    return cultureCache;
  }

  const cultures: CurrencyCulture[] = [];

  for (const region of regionCurrencies.keys()) {
    let language = 'en';

    try {
      language = new Intl.Locale(`und-${region}`).maximize().language;
    } catch {
      // Keep the fallback language.
    }

    const described = describeCulture(`${language === 'und' ? 'en' : language}-${region}`);

    if (described != null) {
      cultures.push(described);
    }
  }

  cultureCache = cultures.sort((left, right) => left.cultureName.localeCompare(right.cultureName, 'en'));
  return cultureCache;
}

export function searchCultures(query: string): CurrencyCulture[] {
  const term = query.trim().toLowerCase();
  const cultures = knownCultures();

  if (term.length === 0) {
    return SUGGESTED_CULTURES
      .map(culture => cultures.find(item => item.culture === culture) ?? describeCulture(culture))
      .filter((item): item is CurrencyCulture => item != null);
  }

  const rank = (item: CurrencyCulture): number => {
    const code = item.code.toLowerCase();
    const culture = item.culture.toLowerCase();

    if (code === term || culture === term) return 0;
    if (code.startsWith(term) || culture.startsWith(term)) return 1;
    const names = `${item.currencyName} ${item.cultureName}`.toLowerCase();

    // "dan" should find Danish before Jordanian.
    if (names.split(/[\s()]+/).some(word => word.startsWith(term))) return 2;
    if (names.includes(term)) return 3;
    return -1;
  };

  const results = cultures
    .map(item => ({ item, rank: rank(item) }))
    .filter(result => result.rank >= 0)
    .sort((left, right) => left.rank - right.rank)
    .map(result => result.item);

  // A culture that is not the region's main one, such as fr-CH or en-IS, can be typed in full.
  if (/^[a-z]{2,3}(-[a-z]{4})?-[a-z]{2}$/i.test(term)) {
    const typed = describeCulture(term);

    if (typed != null && !results.some(item => item.culture === typed.culture)) {
      results.unshift(typed);
    }
  }

  return results.slice(0, MAX_RESULTS);
}

/** The decimals a .NET currency format string (`C`, `C0`, `C2`) asks for, or undefined for other formats. */
export function standardFormatDecimals(format: string): number | 'default' | undefined {
  const match = /^c(\d{0,2})$/i.exec(format.trim());

  if (match == null) {
    return undefined;
  }

  return match[1].length === 0 ? 'default' : Number.parseInt(match[1], 10);
}

/** An example price, or an empty string when the browser cannot format the culture the way .NET will. */
export function previewPrice(culture: string, format: string): string {
  const described = describeCulture(culture);
  const decimals = standardFormatDecimals(format);

  if (described == null || decimals == null) {
    return '';
  }

  const digits = decimals === 'default' ? {} : { minimumFractionDigits: decimals, maximumFractionDigits: decimals };

  try {
    // Ekom writes Icelandic prices with its own culture ("kr", no decimals), which browsers often lack anyway.
    if (new Intl.Locale(described.culture).language === 'is') {
      const number = new Intl.NumberFormat('de-DE', decimals === 'default' ? { maximumFractionDigits: 0 } : digits);
      return `${number.format(PREVIEW_AMOUNT)} kr`;
    }

    if (Intl.NumberFormat.supportedLocalesOf([described.culture]).length === 0) {
      return '';
    }

    return new Intl.NumberFormat(described.culture, { style: 'currency', currency: described.code, ...digits }).format(PREVIEW_AMOUNT);
  } catch {
    return '';
  }
}

function escapeHtml(value: string): string {
  return value
    .replace(/&/g, '&amp;')
    .replace(/</g, '&lt;')
    .replace(/>/g, '&gt;')
    .replace(/"/g, '&quot;');
}

const ICONS = {
  up: '<svg viewBox="0 0 16 16" aria-hidden="true"><path d="M8 3.5 3 8.5l1.1 1.1L7.2 6.4V13h1.6V6.4l3.1 3.2L13 8.5z"/></svg>',
  down: '<svg viewBox="0 0 16 16" aria-hidden="true"><path d="M8 12.5 3 7.5l1.1-1.1 3.1 3.2V3h1.6v6.6l3.1-3.2L13 7.5z"/></svg>',
  remove: '<svg viewBox="0 0 16 16" aria-hidden="true"><path d="M6 2h4l.5 1H13v1.5H3V3h2.5zM4 5.5h8l-.6 8a1 1 0 0 1-1 .9H5.6a1 1 0 0 1-1-.9z"/></svg>',
};

const STYLES = `
  .ekom-currency-picker { display: grid; gap: var(--uui-size-space-4, 12px); max-width: 820px; color: var(--uui-color-text, #1b264f); }
  .ekom-currency-picker p { margin: 0; }
  .ekom-currency-list { display: grid; gap: var(--uui-size-space-2, 6px); margin: 0; padding: 0; list-style: none; }
  .ekom-currency-row { display: grid; grid-template-columns: auto minmax(120px, 1fr) 190px 110px auto; align-items: center; gap: var(--uui-size-space-4, 12px); padding: var(--uui-size-space-3, 9px) var(--uui-size-space-4, 12px); border: 1px solid var(--uui-color-border, #d8d7d9); border-radius: var(--uui-border-radius, 3px); background: var(--uui-color-surface, #fff); }
  .ekom-currency-code { flex: none; min-width: 46px; padding: 4px 6px; border-radius: var(--uui-border-radius, 3px); background: var(--uui-color-surface-alt, #f3f3f5); font-weight: 700; font-size: 13px; letter-spacing: 0.04em; text-align: center; }
  .ekom-currency-name { min-width: 0; display: grid; gap: 2px; }
  .ekom-currency-name strong { display: flex; flex-wrap: wrap; align-items: center; gap: 8px; font-weight: 600; }
  .ekom-currency-name small, .ekom-currency-hint, .ekom-currency-empty { color: var(--uui-color-text-alt, #515054); font-size: 12px; }
  .ekom-currency-default { padding: 1px 7px; border-radius: 10px; background: var(--uui-color-positive, #2bc37c); color: var(--uui-color-positive-contrast, #fff); font-size: 11px; font-weight: 600; }
  .ekom-currency-unknown { color: var(--uui-color-danger, #d42054); }
  .ekom-currency-format { display: grid; gap: 2px; font-size: 12px; color: var(--uui-color-text-alt, #515054); }
  .ekom-currency-format > span { display: grid; gap: 4px; }
  .ekom-currency-format select, .ekom-currency-format input { width: 100%; }
  .ekom-currency-preview { text-align: right; font-variant-numeric: tabular-nums; font-weight: 600; white-space: nowrap; }
  .ekom-currency-preview small { display: block; font-weight: 400; color: var(--uui-color-text-alt, #515054); font-size: 11px; }
  .ekom-currency-actions { display: flex; flex: none; gap: 2px; }
  .ekom-currency-picker select, .ekom-currency-picker input { box-sizing: border-box; min-height: 32px; border: 1px solid var(--uui-color-border, #d8d7d9); border-radius: var(--uui-border-radius, 3px); padding: 4px 8px; background: var(--uui-color-surface, #fff); color: var(--uui-color-text, #1b264f); font: inherit; }
  .ekom-currency-picker input[data-custom-format] { font-family: monospace; }
  .ekom-currency-picker select:focus, .ekom-currency-picker input:focus { outline: none; border-color: var(--uui-color-focus, #3879ff); }
  .ekom-currency-actions button { display: grid; place-items: center; width: 30px; height: 30px; padding: 0; border: 0; border-radius: var(--uui-border-radius, 3px); background: transparent; color: var(--uui-color-interactive, #1b264f); cursor: pointer; }
  .ekom-currency-actions button:hover:not(:disabled) { background: var(--uui-color-surface-emphasis, #e9e9eb); }
  .ekom-currency-actions button[data-action='remove']:hover:not(:disabled) { color: var(--uui-color-danger, #d42054); }
  .ekom-currency-actions svg { width: 16px; height: 16px; fill: currentColor; }
  .ekom-currency-picker :disabled { cursor: not-allowed; opacity: 0.45; }
  .ekom-currency-empty { padding: var(--uui-size-space-4, 12px); border: 1px dashed var(--uui-color-border, #d8d7d9); border-radius: var(--uui-border-radius, 3px); }
  .ekom-currency-add { position: relative; display: grid; gap: 4px; }
  .ekom-currency-add label { font-weight: 600; }
  .ekom-currency-add input { width: 100%; }
  .ekom-currency-results { position: absolute; z-index: 10; top: 100%; left: 0; right: 0; max-height: 280px; margin: 2px 0 0; padding: 4px; overflow-y: auto; list-style: none; border: 1px solid var(--uui-color-border, #d8d7d9); border-radius: var(--uui-border-radius, 3px); background: var(--uui-color-surface, #fff); box-shadow: var(--uui-shadow-depth-3, 0 6px 16px rgba(0, 0, 0, 0.18)); }
  .ekom-currency-results[hidden] { display: none; }
  .ekom-currency-results li { display: flex; align-items: center; gap: 12px; padding: 6px 8px; border-radius: var(--uui-border-radius, 3px); cursor: pointer; }
  .ekom-currency-results li[aria-selected='true'] { background: var(--uui-color-surface-emphasis, #e9e9eb); }
  .ekom-currency-results li[aria-disabled='true'] { cursor: default; opacity: 0.5; }
  .ekom-currency-results li span:nth-child(2) { flex: 1; min-width: 0; }
  .ekom-currency-results li small { color: var(--uui-color-text-alt, #515054); font-size: 12px; white-space: nowrap; }
  .ekom-currency-results .ekom-currency-none { cursor: default; color: var(--uui-color-text-alt, #515054); }
`;

export class EkomCurrencyPickerElement extends HTMLElement implements UmbPropertyEditorUiElement {
  manifest?: ManifestPropertyEditorUi;
  name?: string;
  dataSourceAlias?: string;
  config?: UmbPropertyEditorConfigCollection;
  mandatory?: boolean;
  mandatoryMessage?: string;

  private list?: HTMLElement;
  private searchInput?: HTMLInputElement;
  private resultsList?: HTMLElement;
  private currencies: CurrencyValue = [];
  private results: CurrencyCulture[] = [];
  private activeResult = 0;
  // Rows whose format select shows "Custom" although the stored format is still a standard one.
  private customFormatRows = new Set<number>();

  get value(): CurrencyValue {
    return this.currencies;
  }

  set value(value: unknown) {
    this.currencies = this.normalizeValue(value);
    this.customFormatRows.clear();
    this.renderList();
  }

  get readonly(): boolean {
    return this.hasAttribute('readonly');
  }

  set readonly(value: boolean) {
    this.toggleAttribute('readonly', value);
    this.renderList();
    this.searchInput?.toggleAttribute('disabled', value);
  }

  override connectedCallback(): void {
    this.render();
  }

  private render(): void {
    this.innerHTML = `
      <style>${STYLES}</style>
      <div class="ekom-currency-picker">
        <ul class="ekom-currency-list"></ul>
        <div class="ekom-currency-add">
          <label for="ekom-currency-search">Add a currency</label>
          <input id="ekom-currency-search" type="text" role="combobox" autocomplete="off" spellcheck="false"
            aria-expanded="false" aria-controls="ekom-currency-results"
            placeholder="Search by currency, country or culture, for example EUR, Iceland or da-DK" />
          <ul id="ekom-currency-results" class="ekom-currency-results" role="listbox" hidden></ul>
          <p class="ekom-currency-hint">The country decides the currency and how prices are written. The first currency is the default.</p>
        </div>
      </div>
    `;

    this.list = this.querySelector<HTMLElement>('.ekom-currency-list') ?? undefined;
    this.searchInput = this.querySelector<HTMLInputElement>('.ekom-currency-add input') ?? undefined;
    this.resultsList = this.querySelector<HTMLElement>('.ekom-currency-results') ?? undefined;

    this.list?.addEventListener('click', event => this.onListClick(event));
    this.list?.addEventListener('change', event => this.onListChange(event));
    this.searchInput?.addEventListener('focus', () => this.openResults());
    this.searchInput?.addEventListener('input', () => this.openResults());
    this.searchInput?.addEventListener('blur', () => this.closeResults());
    this.searchInput?.addEventListener('keydown', event => this.onSearchKeydown(event));
    // mousedown, so the choice is taken before the input loses focus and closes the list.
    this.resultsList?.addEventListener('mousedown', event => this.onResultMouseDown(event));

    this.searchInput?.toggleAttribute('disabled', this.readonly);
    this.renderList();
  }

  private renderList(): void {
    if (this.list == null) {
      return;
    }

    if (this.currencies.length === 0) {
      this.list.innerHTML =
        '<li class="ekom-currency-empty">No currencies added yet. Until one is added, prices use the currency of the store\'s culture.</li>';
      return;
    }

    const disabled = this.readonly ? ' disabled' : '';
    const last = this.currencies.length - 1;

    this.list.innerHTML = this.currencies.map((currency, index) => {
      const described = describeCulture(currency.currencyValue);
      const decimals = standardFormatDecimals(currency.currencyFormat);
      const isCustom = decimals == null || this.customFormatRows.has(index);
      const selected = isCustom ? CUSTOM_FORMAT : decimals === 'default' ? 'C' : `C${decimals}`;
      const standardOptions: [string, string][] = [
        ['C', 'Standard for the currency'],
        ['C0', 'No decimals'],
        ['C2', '2 decimals'],
      ];

      if (!isCustom && !standardOptions.some(([value]) => value === selected)) {
        standardOptions.push([selected, `${decimals} decimals`]);
      }

      const options = [...standardOptions, [CUSTOM_FORMAT, 'Custom format']]
        .map(([value, label]) => `<option value="${value}"${value === selected ? ' selected' : ''}>${label}</option>`)
        .join('');
      const preview = previewPrice(currency.currencyValue, currency.currencyFormat);
      const name = described == null
        ? `<strong class="ekom-currency-unknown">Unknown culture</strong>`
        : `<strong>${escapeHtml(described.currencyName)}${index === 0 ? '<span class="ekom-currency-default" title="Used when the visitor has not chosen a currency and none matches the site language">Default</span>' : ''}</strong>`;
      const label = escapeHtml(described?.code ?? currency.currencyValue);

      return `
        <li class="ekom-currency-row" data-index="${index}">
          <span class="ekom-currency-code">${escapeHtml(described?.code ?? '?')}</span>
          <div class="ekom-currency-name">
            ${name}
            <small>${described == null ? '' : `${escapeHtml(described.cultureName)} &middot; `}${escapeHtml(currency.currencyValue)}</small>
          </div>
          <label class="ekom-currency-format">
            Decimals
            <span>
              <select data-format aria-label="Decimals for ${label}"${disabled}>${options}</select>
              ${isCustom ? `<input data-custom-format type="text" value="${escapeHtml(currency.currencyFormat)}" aria-label=".NET format string for ${label}" autocomplete="off" spellcheck="false"${disabled} />` : ''}
            </span>
          </label>
          <span class="ekom-currency-preview">${preview.length > 0 ? `${escapeHtml(preview)}<small>Example price</small>` : ''}</span>
          <span class="ekom-currency-actions">
            <button type="button" data-action="up" title="Move up" aria-label="Move ${label} up"${index === 0 ? ' disabled' : disabled}>${ICONS.up}</button>
            <button type="button" data-action="down" title="Move down" aria-label="Move ${label} down"${index === last ? ' disabled' : disabled}>${ICONS.down}</button>
            <button type="button" data-action="remove" title="Remove" aria-label="Remove ${label}"${disabled}>${ICONS.remove}</button>
          </span>
        </li>`;
    }).join('');
  }

  private rowIndex(target: EventTarget | null): number {
    const row = (target as Element | null)?.closest?.('[data-index]');
    return row == null ? -1 : Number.parseInt(row.getAttribute('data-index') ?? '-1', 10);
  }

  private onListClick(event: Event): void {
    const button = (event.target as Element | null)?.closest?.('button[data-action]');
    const index = this.rowIndex(event.target);

    if (this.readonly || button == null || index < 0) {
      return;
    }

    event.preventDefault();
    const action = button.getAttribute('data-action');
    const next = [...this.currencies];

    if (action === 'remove') {
      next.splice(index, 1);
    } else {
      const target = action === 'up' ? index - 1 : index + 1;

      if (target < 0 || target >= next.length) {
        return;
      }

      [next[index], next[target]] = [next[target], next[index]];
    }

    this.customFormatRows.clear();
    this.setCurrencies(next);
    this.querySelector<HTMLElement>(`[data-index="${action === 'up' ? index - 1 : action === 'down' ? index + 1 : -1}"] [data-action="${action}"]:not(:disabled)`)?.focus();
  }

  private onListChange(event: Event): void {
    const target = event.target as HTMLInputElement | HTMLSelectElement | null;
    const index = this.rowIndex(target);

    if (this.readonly || target == null || index < 0) {
      return;
    }

    if (target.hasAttribute('data-format')) {
      if (target.value === CUSTOM_FORMAT) {
        // Keeps the stored format until a custom one is typed.
        this.customFormatRows.add(index);
        this.renderList();
        this.querySelector<HTMLElement>(`[data-index="${index}"] [data-custom-format]`)?.focus();
        return;
      }

      this.customFormatRows.delete(index);
      this.setFormat(index, target.value);
      return;
    }

    if (target.hasAttribute('data-custom-format')) {
      const format = target.value.trim();
      this.setFormat(index, format.length > 0 ? format : 'C');
    }
  }

  private setFormat(index: number, currencyFormat: string): void {
    this.setCurrencies(this.currencies.map((item, itemIndex) => itemIndex === index ? { ...item, currencyFormat } : item));
  }

  private setCurrencies(currencies: CurrencyValue): void {
    this.currencies = currencies.map((item, index) => ({ ...item, sort: index }));
    this.renderList();
    this.dispatchEvent(new UmbChangeEvent());
  }

  private isAdded(culture: string): boolean {
    return this.currencies.some(item => item.currencyValue.toLowerCase() === culture.toLowerCase());
  }

  private openResults(): void {
    if (this.readonly || this.searchInput == null || this.resultsList == null) {
      return;
    }

    this.results = searchCultures(this.searchInput.value);
    this.activeResult = Math.max(0, this.results.findIndex(item => !this.isAdded(item.culture)));
    this.renderResults();
    this.resultsList.hidden = false;
    this.searchInput.setAttribute('aria-expanded', 'true');
  }

  private closeResults(): void {
    if (this.resultsList != null) {
      this.resultsList.hidden = true;
    }

    this.searchInput?.setAttribute('aria-expanded', 'false');
  }

  private renderResults(): void {
    if (this.resultsList == null) {
      return;
    }

    if (this.results.length === 0) {
      this.resultsList.innerHTML =
        '<li class="ekom-currency-none">No match. Try a currency code, a country, or a culture name such as fr-CH.</li>';
      return;
    }

    this.resultsList.innerHTML = this.results.map((item, index) => {
      const added = this.isAdded(item.culture);

      return `
        <li role="option" data-result="${index}" aria-selected="${index === this.activeResult && !added}" aria-disabled="${added}">
          <span class="ekom-currency-code">${escapeHtml(item.code)}</span>
          <span>${escapeHtml(item.currencyName)}</span>
          <small>${added ? 'Added' : `${escapeHtml(item.cultureName)} &middot; ${escapeHtml(item.culture)}`}</small>
        </li>`;
    }).join('');

    this.resultsList.querySelector('[aria-selected="true"]')?.scrollIntoView?.({ block: 'nearest' });
  }

  private onSearchKeydown(event: KeyboardEvent): void {
    if (event.key === 'Escape') {
      this.closeResults();
      return;
    }

    if (event.key === 'ArrowDown' || event.key === 'ArrowUp') {
      event.preventDefault();

      if (this.resultsList?.hidden !== false) {
        this.openResults();
        return;
      }

      const step = event.key === 'ArrowDown' ? 1 : -1;
      let next = this.activeResult;

      for (let attempts = 0; attempts < this.results.length; attempts += 1) {
        next = (next + step + this.results.length) % this.results.length;

        if (!this.isAdded(this.results[next].culture)) {
          this.activeResult = next;
          break;
        }
      }

      this.renderResults();
      return;
    }

    if (event.key === 'Enter') {
      // Never let Enter submit the surrounding backoffice form.
      event.preventDefault();

      if (this.resultsList?.hidden === false) {
        this.addCurrency(this.results[this.activeResult]);
      }
    }
  }

  private onResultMouseDown(event: Event): void {
    event.preventDefault();
    const option = (event.target as Element | null)?.closest?.('[data-result]');

    if (option != null) {
      this.addCurrency(this.results[Number.parseInt(option.getAttribute('data-result') ?? '-1', 10)]);
    }
  }

  private addCurrency(item: CurrencyCulture | undefined): void {
    if (this.readonly || item == null || this.isAdded(item.culture)) {
      return;
    }

    if (this.searchInput != null) {
      this.searchInput.value = '';
    }

    this.closeResults();
    this.setCurrencies([...this.currencies, { currencyFormat: 'C', currencyValue: item.culture, sort: this.currencies.length }]);
  }

  private normalizeValue(value: unknown): CurrencyValue {
    if (!Array.isArray(value)) {
      return [];
    }

    return value
      .filter(item => item != null && typeof item === 'object')
      .map((item, index) => {
        const currency = item as Partial<CurrencyItem> & { Sort?: number };

        return {
          currencyFormat: currency.currencyFormat ?? '',
          currencyValue: currency.currencyValue ?? '',
          sort: currency.sort ?? currency.Sort ?? index,
        };
      })
      .sort((left, right) => left.sort - right.sort);
  }
}

customElements.define('ekom-currency-picker', EkomCurrencyPickerElement);

export default EkomCurrencyPickerElement;

declare global {
  interface HTMLElementTagNameMap {
    'ekom-currency-picker': EkomCurrencyPickerElement;
  }
}
