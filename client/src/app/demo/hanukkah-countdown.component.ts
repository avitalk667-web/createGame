import { AfterViewInit, ChangeDetectionStrategy, Component, ElementRef, OnDestroy, computed, effect, inject, input, signal } from '@angular/core';
import { HanukkahInfo, demoTrack } from './demo.api';

interface Unit { label: string; value: string }

/** Days, hours, minutes and seconds left until `target` (ms), never negative; null once it passed. */
export function countdownParts(leftMs: number): { days: number; hours: number; minutes: number; seconds: number } | null {
  if (!(leftMs > 0)) return null;
  const t = Math.floor(leftMs / 1000);
  return { days: Math.floor(t / 86400), hours: Math.floor((t % 86400) / 3600), minutes: Math.floor((t % 3600) / 60), seconds: t % 60 };
}

/**
 * The countdown to Hanukkah on the taste's finish screen. The target and the clock both come from the server (the
 * device's own clock may be wrong), so a refresh shows the same time. Never counts below zero: once the first candle
 * is lit it says the holiday is here instead. It counts the holiday, not the coupon (the coupon has its own expiry).
 */
@Component({
  selector: 'px-hanukkah-countdown',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    @if (units(); as list) {
      <div class="frame" role="timer" [attr.aria-label]="'הזמן שנותר עד חנוכה: ' + spoken()">
        <p class="label">הזמן שנותר עד כניסת חנוכה</p>
        <div class="units" aria-hidden="true">
          @for (u of list; track u.label) {
            <div class="unit">
              <div class="digits">
                <!-- a new element for every new value: the flip runs once per change -->
                @for (v of [u.value]; track v) { <b class="flip">{{ v }}</b> }
              </div>
              <span>{{ u.label }}</span>
            </div>
          }
        </div>
        @for (p of [pulse()]; track p) { <i class="pulse" aria-hidden="true"></i> }
        @if (eve(); as e) { <p class="when">הנר הראשון: {{ e }}</p> }
      </div>
    } @else if (here()) {
      <div class="frame here" role="status">
        <p class="here-title">🕎 חנוכה כבר כאן – ההרפתקה שלכם מחכה!</p>
        <p class="when">רוכשים עכשיו ומתחילים לשחק עוד הערב.</p>
      </div>
    }
  `,
  styles: [`
    :host { display:block; }
    .frame { position:relative; width:fit-content; max-width:100%; margin: 0 auto; padding: .7rem clamp(.8rem, 3vw, 1.6rem) .6rem; border-radius: 18px; text-align:center;
      background: linear-gradient(180deg, #0d1a44, #070d26); border: 2px solid rgba(240,200,110,.85);
      box-shadow: 0 0 0 4px rgba(240,200,110,.10), 0 0 28px rgba(240,200,110,.28), inset 0 0 22px rgba(240,200,110,.10);
      animation: grow .7s cubic-bezier(.2,.9,.3,1.2) both .25s; }
    .label { margin:0 0 .45rem; color:#ffe6a8; font-weight:700; font-size: clamp(.85rem, 2.4vw, 1rem); }
    .units { display:flex; gap: clamp(.35rem, 2vw, .9rem); justify-content:center; direction: rtl; }
    .unit { display:flex; flex-direction:column; align-items:center; gap:.25rem; min-width: clamp(58px, 15vw, 92px); }
    .digits { position:relative; width:100%; height: clamp(54px, 13vw, 84px); perspective: 300px; border-radius: 12px; overflow:hidden;
      background: linear-gradient(180deg, #16244f 0 50%, #0f1b40 50% 100%); border:1px solid rgba(240,200,110,.45); box-shadow: inset 0 -2px 8px rgba(0,0,0,.4); }
    .digits::after { content:''; position:absolute; inset-inline:0; top:50%; height:1px; background: rgba(0,0,0,.55); }
    .flip { position:absolute; inset:0; display:grid; place-items:center; font: 800 clamp(1.9rem, 7.6vw, 3.1rem)/1 var(--font-title); font-variant-numeric: tabular-nums;
      background: linear-gradient(180deg, #fff3c9 10%, #f2cd6c 55%, #c9952e 95%); -webkit-background-clip:text; background-clip:text; color: transparent;
      transform-origin: 50% 50%; animation: flip .45s cubic-bezier(.3,.7,.3,1) both; }
    .unit span { color: var(--muted); font-size: clamp(.78rem, 2.2vw, .92rem); font-weight:700; }
    .pulse { position:absolute; inset:-2px; border-radius: 18px; pointer-events:none; border:2px solid rgba(255,220,140,.9); animation: pulse 1s ease-out both; }
    .when { margin:.45rem 0 0; color: var(--muted); font-size:.85rem; }
    .here { padding: .9rem 1.4rem; }
    .here-title { margin:0; font: 800 clamp(1.2rem, 4vw, 1.6rem)/1.3 var(--font-title); color: var(--gold-2); }
    @keyframes flip { from { transform: rotateX(-80deg); opacity:.2; } to { transform: none; opacity:1; } }
    @keyframes pulse { from { opacity:.55; transform: scale(1); } to { opacity:0; transform: scale(1.04); } }
    @keyframes grow { from { opacity:0; transform: scale(.85); } }
    @media (prefers-reduced-motion: reduce) { .frame, .flip { animation:none; } .pulse { display:none; } }
  `],
})
export class HanukkahCountdownComponent implements AfterViewInit, OnDestroy {
  /** From GET /api/taste/hanukkah; null while it loads (nothing is shown). */
  info = input<HanukkahInfo | null>(null);

  private host = inject<ElementRef<HTMLElement>>(ElementRef);
  private skew = 0;
  private timer?: ReturnType<typeof setInterval>;
  private observer?: IntersectionObserver;
  private now = signal(Date.now());

  private left = computed(() => {
    const i = this.info();
    return i ? Date.parse(i.startsAt) - this.now() : 0;
  });
  private parts = computed(() => (this.info()?.enabled ? countdownParts(this.left()) : null));
  /** The seconds value: a new pulse element each second. */
  pulse = computed(() => this.parts()?.seconds ?? -1);
  here = computed(() => {
    const i = this.info();
    return !!i?.enabled && this.left() <= 0 && this.now() < Date.parse(i.endsAt);
  });
  units = computed<Unit[] | null>(() => {
    const p = this.parts();
    if (!p) return null;
    const two = (n: number) => String(n).padStart(2, '0');
    // in the order they appear from right to left (the row is RTL): seconds on the right, days on the left
    return [
      { label: 'שניות', value: two(p.seconds) },
      { label: 'דקות', value: two(p.minutes) },
      { label: 'שעות', value: two(p.hours) },
      { label: 'ימים', value: String(p.days) },
    ];
  });
  /**
   * "ערב יום שישי, 04.12.2026" in Israel time: the evening, never an exact minute (the candle time depends on the place,
   * and on a Friday it is lit before Shabbat, earlier than the countdown's target).
   */
  eve = computed(() => {
    const i = this.info();
    if (!i) return null;
    const at = new Date(i.startsAt);
    const opts = { timeZone: 'Asia/Jerusalem' } as const;
    try {
      const day = new Intl.DateTimeFormat('he-IL', { ...opts, weekday: 'long' }).format(at);
      const date = new Intl.DateTimeFormat('he-IL', { ...opts, day: '2-digit', month: '2-digit', year: 'numeric' }).format(at).replace(/\//g, '.');
      return `ערב ${day}, ${date}`;
    } catch {
      return i.startsAtText.split(' ')[0];
    }
  });
  spoken = computed(() => {
    const p = this.parts();
    return p ? `${p.days} ימים, ${p.hours} שעות ו־${p.minutes} דקות` : '';
  });

  constructor() {
    // the server's clock: the difference is taken once, when the answer arrives
    effect(() => {
      const i = this.info();
      if (!i) return;
      this.skew = Date.parse(i.serverNow) - Date.now();
      this.tick();
    });
  }

  ngAfterViewInit() {
    this.timer = setInterval(() => this.tick(), 1000);
    // counted once it is actually on the screen (the server keeps one per session)
    if (typeof IntersectionObserver === 'function') {
      this.observer = new IntersectionObserver((entries) => {
        this.visible = entries.some((e) => e.isIntersecting);
        this.report();
      }, { threshold: 0.6 });
      this.observer.observe(this.host.nativeElement);
    }
  }

  private visible = false;
  private reported = false;

  /** countdown_view: once, when the clock (or the "already here" line) is on the screen. */
  private report() {
    if (this.reported || !this.visible || !(this.units() || this.here())) return;
    this.reported = true;
    demoTrack('countdown_view');
    this.observer?.disconnect();
  }

  private tick() {
    this.now.set(Date.now() + this.skew);
    this.report();
  }

  ngOnDestroy() {
    clearInterval(this.timer);
    this.observer?.disconnect();
  }
}
