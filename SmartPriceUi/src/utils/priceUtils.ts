import type { HistoryEvent, PricePoint, PriceStats } from "../types/tracker";
import { DAY } from "../constants/stores";

export const fmt = (n: number): string =>
  Math.round(n).toLocaleString("ru-RU");

export const fmtDate = (t: number): string =>
  new Date(t).toLocaleDateString("ru-RU", { day: "numeric", month: "short" });

export function calcStats(series: PricePoint[]): PriceStats {
  const prices = series.map((d) => d.price);
  const current = prices[prices.length - 1];
  const first = prices[0];
  const min = Math.min(...prices);
  const max = Math.max(...prices);
  const minDate = series.find((d) => d.price === min)!.t;
  const changePct = ((current - first) / first) * 100;
  const daysSinceMin = Math.round((Date.now() - minDate) / DAY);
  return { current, first, min, max, minDate, daysSinceMin, changePct, nearMin: current <= min * 1.03 };
}

export function calcHistory(series: PricePoint[]): HistoryEvent[] {
  const events: HistoryEvent[] = [];
  for (let i = 1; i < series.length; i++) {
    const a = series[i - 1].price, b = series[i].price;
    if (Math.abs(b - a) / a > 0.012) {
      events.push({ t: series[i].t, from: a, to: b, pct: ((b - a) / a) * 100 });
    }
  }
  return events.reverse().slice(0, 9);
}
