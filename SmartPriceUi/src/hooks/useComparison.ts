import { useEffect, useMemo, useState } from "react";
import { DAY, STORES } from "../constants/stores";
import type { StoreKey } from "../types/tracker";
import { fmt, fmtDate } from "../utils/priceUtils";
import { api, itemsApi } from "../api/apiClient";

interface ApiCompareItem {
  id: number;
  title: string;
  sub: string;
  store: StoreKey;
  url: string;
  targetPrice: number;
  current: number | null;
  min: number | null;
  max: number | null;
  history: { t: number; price: number }[];
}

export interface StoreSnapshot {
  store: StoreKey;
  name: string;
  color: string;
  bg: string;
  current: number;
  min: number;
  max: number;
  changePct: number;
  url: string;
}

export interface SavingsSummary {
  cheapest: StoreSnapshot;
  priciest: StoreSnapshot;
  savingsNow: number;
  savingsPct: number;
  maxHistoricSavings: number;
  maxHistoricDate: number;
}

export interface ProductGroup {
  groupId: string;
  title: string;
  stores: StoreKey[];
}

export function useComparison() {
  const [groups, setGroups]       = useState<ProductGroup[]>([]);
  const [groupIdx, setGroupIdx]   = useState(0);
  const [range, setRange]         = useState(90);
  const [rawData, setRawData]     = useState<ApiCompareItem[]>([]);
  const [loadingGroups, setLoadingGroups] = useState(true);
  const [loadingData, setLoadingData]     = useState(false);

  // ── Step 1: discover product groups from tracked items ─────────────────
  useEffect(() => {
    itemsApi.getAll().then((items) => {
      const map = new Map<string, { title: string; stores: Set<StoreKey> }>();
      for (const item of items) {
        if (!item.productGroupId) continue;
        if (!map.has(item.productGroupId))
          map.set(item.productGroupId, { title: item.title, stores: new Set() });
        map.get(item.productGroupId)!.stores.add(item.store as StoreKey);
      }

      const found: ProductGroup[] = [];
      for (const [groupId, { title, stores }] of map.entries()) {
        if (stores.size >= 2)
          found.push({ groupId, title, stores: [...stores] });
      }

      setGroups(found);
      setLoadingGroups(false);
    });
  }, []);

  // ── Step 2: fetch comparison data for selected group ──────────────────
  const selectedTitle = groups[groupIdx]?.title;

  useEffect(() => {
    if (!selectedTitle) return;
    setLoadingData(true);
    api
      .get<ApiCompareItem[]>(
        `/api/comparison?title=${encodeURIComponent(selectedTitle)}&days=${range >= 999 ? 365 : range}`
      )
      .then((r) => { setRawData(r.data); setLoadingData(false); });
  }, [selectedTitle, range]);

  // ── Build chart data — aligned time series ─────────────────────────────
  const chartData = useMemo(() => {
    if (!rawData.length) return [];
    const cutoff = Date.now() - range * DAY;
    const series = rawData.map((item) => ({
      store: item.store,
      points: item.history.filter((p) => p.t >= cutoff),
    }));
    const base = series[0]?.points ?? [];
    return base.map((pt, i) => {
      const row: Record<string, number> = { t: pt.t };
      for (const s of series) row[s.store] = s.points[i]?.price ?? pt.price;
      return row;
    });
  }, [rawData, range]);

  // ── Per-store snapshots ────────────────────────────────────────────────
  const snapshots = useMemo<StoreSnapshot[]>(() =>
    rawData
      .filter((item) => item.current !== null)
      .map((item) => {
        const prices = item.history.map((p) => p.price);
        const first  = prices[0] ?? item.current!;
        const cfg    = STORES[item.store];
        return {
          store:     item.store,
          name:      cfg.name,
          color:     cfg.c,
          bg:        cfg.bg,
          current:   item.current!,
          min:       item.min ?? item.current!,
          max:       item.max ?? item.current!,
          changePct: first ? ((item.current! - first) / first) * 100 : 0,
          url:       item.url,
        };
      }),
  [rawData]);

  // ── Savings ────────────────────────────────────────────────────────────
  const savings = useMemo<SavingsSummary | null>(() => {
    if (snapshots.length < 2) return null;
    const sorted   = [...snapshots].sort((a, b) => a.current - b.current);
    const cheapest = sorted[0];
    const priciest = sorted[sorted.length - 1];
    const savingsNow = priciest.current - cheapest.current;
    const savingsPct = (savingsNow / priciest.current) * 100;

    let maxGap = 0, maxDate = Date.now();
    if (chartData.length) {
      const storeKeys = snapshots.map((s) => s.store);
      for (const row of chartData) {
        const vals = storeKeys.map((k) => row[k]).filter(Boolean);
        if (vals.length < 2) continue;
        const gap = Math.max(...vals) - Math.min(...vals);
        if (gap > maxGap) { maxGap = gap; maxDate = row.t; }
      }
    }
    return { cheapest, priciest, savingsNow, savingsPct, maxHistoricSavings: maxGap, maxHistoricDate: maxDate };
  }, [snapshots, chartData]);

  const savingsVerdict = useMemo(() => {
    if (!savings) return "";
    const { cheapest, priciest, savingsNow, savingsPct } = savings;
    if (savingsPct >= 10)
      return `🟢 Разрыв значительный: ${fmt(savingsNow)} Br (${savingsPct.toFixed(1)}%). Берём у ${cheapest.name}.`;
    if (savingsPct >= 4)
      return `🟡 Умеренная экономия: ${fmt(savingsNow)} Br (${savingsPct.toFixed(1)}%). ${cheapest.name} выгоднее.`;
    return `⚪ Цены почти одинаковые — разница ${fmt(savingsNow)} Br. Выбирай по удобству доставки.`;
  }, [savings]);

  const product = groups[groupIdx]
    ? { title: groups[groupIdx].title, sub: rawData[0]?.sub ?? "" }
    : { title: "", sub: "" };

  return {
    groups, groupIdx, setGroupIdx,
    product, chartData, snapshots, savings, savingsVerdict,
    range, setRange,
    loading: loadingGroups || loadingData,
    noGroups: !loadingGroups && groups.length === 0,
  };
}
