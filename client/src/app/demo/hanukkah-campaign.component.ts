import { AfterViewInit, ChangeDetectionStrategy, Component, ElementRef, OnDestroy, OnInit, computed, effect, inject, input, output, viewChildren } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Product, formatAmount, formatPrice, playersLabel } from '../core/models';
import { GameDurationComponent } from '../ui/game-duration.component';
import { HanukkahInfo, demoTrack } from './demo.api';
import { HanukkahCountdownComponent } from './hanukkah-countdown.component';

/** Below this the payment provider is not asked to charge (CouponService.MinimumCharge on the server). */
const MINIMUM_CHARGE = 1;

/**
 * The price the server will charge with a percent coupon: the discount rounded to agorot (half away from zero) and
 * never below the minimum charge — the same as CouponService.Price. Display only: the server prices the order itself.
 */
export function couponPrice(price: number, percent: number): number {
  const raw = (price * percent) / 100;
  const discount = Math.sign(raw) * Math.round(Math.abs(raw) * 100 + Number.EPSILON) / 100;
  const clamped = Math.min(Math.max(discount, 0), Math.max(0, price - MINIMUM_CHARGE));
  return Math.round((price - clamped) * 100) / 100;
}

export interface CampaignPick { product: Product; via: 'card' | 'cta' }

/**
 * "מזמינים עכשיו – ההרפתקה מחכה לכם בחנוכה!": the finish screen of "טעימה מהפורטל" as a pre-order campaign. The games
 * are the site's own list (passed in), the coupon block is the page's own (projected as it is, with its consent and
 * email rules), the countdown counts to the real start of Hanukkah from the server. Every link goes to the game's own
 * page and its existing purchase; nothing here prices or sells anything.
 */
@Component({
  selector: 'px-hanukkah-campaign',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterLink, GameDurationComponent, HanukkahCountdownComponent],
  template: `
    <!-- 1. the opening: an antique gold clock, candles and sparks behind the words -->
    <section class="hero" aria-labelledby="campaign-title">
      <div class="scene" aria-hidden="true">
        <div class="glow"></div>
        <svg class="clock" viewBox="0 0 200 200" [style.--h.deg]="angles.h" [style.--m.deg]="angles.m" [style.--s.deg]="angles.s">
          <defs>
            <radialGradient id="pxClockFace" cx="50%" cy="45%" r="60%"><stop offset="0" stop-color="#21305f"/><stop offset="1" stop-color="#0a1230"/></radialGradient>
            <linearGradient id="pxClockGold" x1="0" y1="0" x2="1" y2="1"><stop offset="0" stop-color="#fff1c2"/><stop offset=".45" stop-color="#e0b95c"/><stop offset="1" stop-color="#8a6420"/></linearGradient>
          </defs>
          <circle cx="100" cy="100" r="96" fill="url(#pxClockGold)"/>
          <circle cx="100" cy="100" r="88" fill="url(#pxClockFace)" stroke="#5c4316" stroke-width="2"/>
          <circle cx="100" cy="100" r="78" fill="none" stroke="rgba(240,200,110,.35)" stroke-width="1"/>
          @for (t of ticks; track t.i) {
            <line x1="100" [attr.y1]="t.big ? 16 : 19" x2="100" y2="24" [attr.stroke-width]="t.big ? 3 : 1.2" stroke="#f2cd6c" [attr.transform]="'rotate(' + t.i * 6 + ' 100 100)'"/>
          }
          @for (n of numerals; track n.label) {
            <text [attr.x]="n.x" [attr.y]="n.y" text-anchor="middle" dominant-baseline="central" class="num">{{ n.label }}</text>
          }
          <g class="hand h"><path d="M97 104 L100 52 L103 104 Z" fill="url(#pxClockGold)"/></g>
          <g class="hand m"><path d="M98 106 L100 32 L102 106 Z" fill="url(#pxClockGold)"/></g>
          <g class="hand s"><line x1="100" y1="114" x2="100" y2="26" stroke="#ffd98a" stroke-width="1.2"/></g>
          <circle cx="100" cy="100" r="5" fill="#f2cd6c"/>
        </svg>
        <svg class="menorah" viewBox="0 0 300 150">
          @for (c of candles(); track c.i) {
            <rect [attr.x]="c.x - 4" [attr.y]="c.top" width="8" [attr.height]="110 - c.top" rx="2" fill="#e9e2f6" opacity=".9"/>
            @if (c.lit) {
              <g class="flame" [style.animation-delay.s]="c.delay"><ellipse [attr.cx]="c.x" [attr.cy]="c.top - 9" rx="4.2" ry="9" fill="#ffd36b"/>
                <ellipse [attr.cx]="c.x" [attr.cy]="c.top - 7" rx="2" ry="5" fill="#fff6d8"/></g>
              <circle class="halo" [attr.cx]="c.x" [attr.cy]="c.top - 9" r="16" fill="rgba(255,200,90,.22)"/>
            }
          }
          <path d="M30 110 H270 M150 110 V140 M110 140 H190" stroke="url(#pxClockGold)" stroke-width="6" stroke-linecap="round" fill="none"/>
        </svg>
        @for (p of sparks; track $index) {
          <i class="spark" [style.left.%]="p.x" [style.top.%]="p.y" [style.animation-delay.s]="p.delay" [style.animation-duration.s]="p.duration" [style.--size.px]="p.size"></i>
        }
      </div>

      <div class="hero-words">
        <p class="kicker">טעימה מהפורטל · הושלמה@if (seconds(); as t) { · ⏱ {{ duration(t) }} }</p>
        <h2 id="campaign-title" class="headline"><span>פיצחתם את הטעימה –</span> <span>אבל ההרפתקה האמיתית רק מתחילה!</span></h2>
        <p class="sub">{{ festive() ? 'החנוכה הזה הולך להיות הרבה יותר מעניין...' : 'ההרפתקה הבאה שלכם כבר מחכה...' }}</p>
      </div>

      <!-- 2. the countdown to the first candle -->
      @if (festive()) { <px-hanukkah-countdown class="countdown" [info]="hanukkah()" /> }

      <div class="hero-cta">
        <button type="button" class="btn primary big" (click)="scrollTo('games')">{{ festive() ? 'לבחירת משחק לחנוכה' : 'לבחירת משחק' }}</button>
        @if (percent(); as d) { <button type="button" class="btn ghost" (click)="scrollTo('coupon')">🎁 <bdi>{{ d }}%</bdi> הנחה אישית</button> }
      </div>
    </section>

    <!-- 3. the message: buy now, play whenever -->
    <section class="pitch reveal" aria-labelledby="pitch-title">
      <h3 id="pitch-title" class="gold-title">מזמינים עכשיו – משחקים מתי שרוצים!</h3>
      <p class="pitch-text">{{ festive() ? 'שריינו לעצמכם חוויית חדר בריחה מיוחדת לחנוכה.' : 'שריינו לעצמכם חוויית חדר בריחה מיוחדת.' }}
        רוכשים היום, מקבלים קוד משחק אישי ושומרים אותו עד לרגע שבו תרצו להתחיל לשחק.</p>
      <ol class="steps">
        <li style="--i:0">
          <svg viewBox="0 0 48 48" aria-hidden="true"><path d="M6 9h6l5 21h21l4-14H15" /><circle cx="20" cy="38" r="3"/><circle cx="34" cy="38" r="3"/></svg>
          <b>בוחרים משחק ורוכשים עכשיו</b>
        </li>
        <li style="--i:1">
          <svg viewBox="0 0 48 48" aria-hidden="true"><path d="M6 14h36v7a4 4 0 0 0 0 8v7H6v-7a4 4 0 0 0 0-8z"/><path d="M30 14v22" stroke-dasharray="3 3"/></svg>
          <b>מקבלים מיד קוד משחק אישי</b>
        </li>
        <li style="--i:2">
          <svg viewBox="0 0 48 48" aria-hidden="true"><rect x="10" y="21" width="28" height="20" rx="3"/><path d="M16 21v-6a8 8 0 0 1 16 0"/><circle cx="24" cy="31" r="2.5"/></svg>
          <b>נכנסים עם הקוד ומשחקים בזמן שנוח לכם</b>
        </li>
      </ol>
    </section>

    <!-- 4. the full games, from the site's own list -->
    <section id="campaign-games" class="games-area" aria-labelledby="games-title">
      <h3 id="games-title" class="gold-title">{{ festive() ? 'בחרו את ההרפתקה שלכם לחנוכה' : 'בחרו את ההרפתקה הבאה שלכם' }}</h3>
      <p class="note">רוכשים עכשיו · מקבלים קוד משחק · משחקים כשנוח לכם</p>
      @if (products(); as list) {
        @if (list.length) {
          <div class="games">
            @for (p of list; track p.id; let i = $index) {
              <article #card class="game" [attr.data-id]="p.id" [style.--i]="i">
                <a class="cover" [routerLink]="['/games', p.id]" (click)="pick(p, 'card')" [attr.aria-label]="'לפרטים על ' + p.name">
                  <img [src]="p.coverImage" [alt]="p.name" loading="lazy" (error)="$any($event.target).style.visibility = 'hidden'" />
                  @if (percent(); as d) { <span class="badge"><bdi>{{ d }}%</bdi> הנחה אישית</span> }
                </a>
                <div class="g-body">
                  <h4><a [routerLink]="['/games', p.id]" (click)="pick(p, 'card')">{{ p.name }}</a></h4>
                  <p class="tagline">{{ p.tagline }}</p>
                  <p class="meta">👥 {{ players(p) }}@if (p.duration) { <span class="dot">·</span><px-game-duration [product]="p" /> }</p>
                  <div class="price">
                    @if (discounted(p); as now) {
                      <s><span class="sr-only">מחיר רגיל: </span><bdi>{{ regular(p) }}</bdi></s>
                      <b><span class="sr-only">מחיר עם ההנחה: </span><bdi>{{ now }}</bdi></b>
                      <small>{{ couponReady() ? 'עם הקופון האישי שלכם' : 'עם הקופון האישי (מקבלים למטה)' }}</small>
                    } @else {
                      <b><bdi>{{ regular(p) }}</bdi></b>
                    }
                  </div>
                  <a class="btn primary buy" [routerLink]="['/games', p.id]" (click)="pick(p, 'cta')">אני רוצה לשחק!</a>
                </div>
              </article>
            }
          </div>
        } @else {
          <p class="muted">המשחקים הבאים בדרך — בינתיים אפשר להציץ <a routerLink="/" fragment="games">בכל המשחקים באתר</a>.</p>
        }
      } @else {
        <div class="games" aria-busy="true">
          @for (s of [0, 1, 2]; track s) { <div class="game skeleton" aria-hidden="true"></div> }
        </div>
        <p class="sr-only" role="status">טוענים את המשחקים…</p>
      }
    </section>

    <!-- 5. the personal coupon (the page's own block: its form, its consent, its expiry) -->
    <section id="campaign-coupon" class="coupon-area" aria-labelledby="coupon-title">
      <h3 id="coupon-title" class="gold-title">מתנה מיוחדת מחכה לכם!</h3>
      @if (percent(); as d) { <p class="coupon-lead">{{ couponReady() ? 'קיבלתם' : 'מחכה לכם' }} <bdi>{{ d }}%</bdi> הנחה על רכישת משחק מלא.</p> }
      <ng-content />
    </section>

    <!-- 6. no reason to wait -->
    <section class="trust" aria-label="למה להזמין עכשיו">
      <div class="promise"><span aria-hidden="true">⏳</span><p><b>לא חייבים לשחק מיד</b> שומרים את קוד המשחק ואת קישור הרכישה, ומתחילים כשרוצים.</p></div>
      <div class="promise"><span aria-hidden="true">🧩</span><p><b>חדר בריחה אינטראקטיבי ומאתגר</b> חידות, רמזים ועולמות תלת־ממד.</p></div>
      <div class="promise"><span aria-hidden="true">👨‍👩‍👧‍👦</span><p><b>עם המשפחה, החברים או הקבוצה</b> {{ groupLine() }}</p></div>
    </section>

    <!-- the call again, at the bottom -->
    <section class="final">
      <p class="final-line">{{ festive() ? 'שריינו את ההרפתקה שלכם לחנוכה – כבר עכשיו.' : 'ההרפתקה שלכם מחכה – כבר עכשיו.' }}</p>
      <div class="row">
        <button type="button" class="btn primary big" (click)="scrollTo('games')">לבחירת משחק</button>
        @if (canReturn()) { <button type="button" class="btn" (click)="back.emit()">חזרה לפורטל</button> }
        <a class="btn ghost" routerLink="/">לדף הבית</a>
      </div>
    </section>
  `,
  styles: [`
    :host { display:block; text-align:center; direction: rtl; }
    section { position:relative; }
    .sr-only { position:absolute; width:1px; height:1px; overflow:hidden; clip:rect(0 0 0 0); white-space:nowrap; }

    /* 1 — hero */
    .hero { padding: .4rem 0 1.1rem; overflow:hidden; border-radius: 18px; isolation:isolate; animation: fade .8s ease both; }
    .scene { position:absolute; inset:0; z-index:-1; pointer-events:none; }
    .glow { position:absolute; left:50%; top:38%; width:min(520px, 90vw); aspect-ratio:1; transform: translate(-50%, -50%); border-radius:50%;
      background: radial-gradient(circle, rgba(255,205,110,.30), rgba(255,205,110,.08) 45%, transparent 70%); animation: breathe 4s ease-in-out infinite; }
    .clock { position:absolute; left:50%; top:34%; width:min(330px, 70vw); transform: translate(-50%, -50%); opacity:.30; filter: drop-shadow(0 0 20px rgba(240,200,110,.45)); }
    .clock .num { font: 700 13px var(--font-title); fill: #f2cd6c; }
    .hand { transform-origin: 100px 100px; transform-box: view-box; }
    .hand.h { transform: rotate(var(--h)); animation: turn-h 43200s linear infinite; }
    .hand.m { transform: rotate(var(--m)); animation: turn-m 3600s linear infinite; }
    .hand.s { transform: rotate(var(--s)); animation: turn-s 60s linear infinite; }
    .menorah { position:absolute; bottom: 0; inset-inline-start: 2%; width: clamp(120px, 22vw, 210px); opacity:.55; }
    .flame { transform-origin: center bottom; transform-box: fill-box; animation: flicker 1.6s ease-in-out infinite alternate; }
    .halo { animation: halo 2.4s ease-in-out infinite; }
    .spark { position:absolute; width: var(--size); height: var(--size); border-radius:50%; background: #ffe39b; box-shadow: 0 0 8px 2px rgba(255,210,120,.7);
      opacity:0; animation: float 7s ease-in-out infinite; }
    .hero-words { position:relative; padding-top: clamp(1.4rem, 6vh, 3rem); }
    .kicker { margin:0; color: #bfe3ff; font-weight:700; font-size:.92rem; letter-spacing:.02em; }
    .headline { margin: .35rem auto .4rem; max-width: 24ch; font: 800 clamp(1.7rem, 5.4vw, 2.9rem)/1.18 var(--font-title); text-wrap: balance;
      background: linear-gradient(100deg, #f2cd6c 0 40%, #fffbe8 50%, #f2cd6c 60% 100%) 100% 0 / 260% 100% no-repeat;
      -webkit-background-clip:text; background-clip:text; color: transparent; filter: drop-shadow(0 2px 10px rgba(0,0,0,.6));
      animation: sweep 2.2s ease-out .6s both; }
    .headline span { display:inline-block; }
    .sub { margin: 0 0 1rem; font-size: clamp(1.05rem, 3vw, 1.3rem); color: var(--text); font-weight:600; animation: fade 1s ease .5s both; }
    .countdown { margin-bottom: 1rem; }
    .hero-cta, .row { display:flex; justify-content:center; flex-wrap:wrap; gap:.6rem; }
    .btn.big { font-size: 1.12rem; padding: .75em 1.6em; min-height: 50px; }

    /* 3 — pitch and steps */
    .pitch { margin: 1rem auto 1.6rem; max-width: 820px; }
    h3.gold-title { font-size: clamp(1.4rem, 4.2vw, 2rem); margin: .2rem 0 .5rem; }
    .pitch-text { margin: 0 auto 1rem; max-width: 60ch; line-height:1.7; color: var(--text); }
    .steps { list-style:none; margin:0; padding:0; display:grid; grid-template-columns: repeat(3, 1fr); gap: .7rem; counter-reset: step; }
    .steps li { counter-increment: step; position:relative; display:flex; flex-direction:column; align-items:center; gap:.45rem; padding: .9rem .7rem .8rem;
      border-radius: 16px; background: linear-gradient(180deg, rgba(240,200,110,.10), rgba(240,200,110,.03)); border:1px solid var(--line);
      animation: rise .6s cubic-bezier(.2,.9,.3,1) both; animation-delay: calc(.15s * var(--i) + .2s); }
    .steps li::before { content: counter(step); position:absolute; top:.45rem; inset-inline-start:.6rem; font: 800 .9rem var(--font-title); color: var(--gold-2); opacity:.8; }
    .steps svg { width: 44px; height: 44px; fill:none; stroke: var(--gold-2); stroke-width: 2.4; stroke-linecap:round; stroke-linejoin:round;
      filter: drop-shadow(0 0 6px rgba(240,200,110,.45)); animation: bob 3.2s ease-in-out infinite; animation-delay: calc(.4s * var(--i)); }
    .steps b { font-size: .98rem; line-height:1.4; }

    /* 4 — games */
    .games-area { margin: .4rem 0 1.6rem; scroll-margin-top: 12px; }
    .note { margin: 0 0 .9rem; color: var(--muted); }
    .games { display:grid; grid-template-columns: repeat(auto-fit, minmax(min(100%, 270px), 1fr)); gap: 1rem; text-align:right; }
    .game { display:flex; flex-direction:column; border-radius:18px; overflow:hidden; background: linear-gradient(180deg, #121c42, #0a1030);
      border:1px solid rgba(240,200,110,.45); box-shadow: 0 8px 24px rgba(0,0,0,.35); transition: transform .25s ease, box-shadow .25s ease, border-color .25s ease;
      animation: rise .6s cubic-bezier(.2,.9,.3,1) both; animation-delay: calc(.08s * var(--i)); }
    .game:hover, .game:focus-within { transform: translateY(-6px); border-color: var(--gold-2); box-shadow: 0 14px 34px rgba(0,0,0,.45), 0 0 26px rgba(240,200,110,.35); }
    .cover { position:relative; display:block; aspect-ratio: 16/9; overflow:hidden; background: var(--bg-2); }
    .cover img { width:100%; height:100%; object-fit:cover; display:block; transform: scale(1.08); animation: settle 1.4s ease-out both; transition: transform .6s ease; }
    .game:hover .cover img { transform: scale(1.06); }
    .badge { position:absolute; top:10px; inset-inline-start:10px; padding:.3em .7em; border-radius:999px; font-weight:800; font-size:.85rem;
      background: linear-gradient(180deg, #ffe39b, #d9a640); color:#2a1a00; box-shadow: 0 4px 12px rgba(0,0,0,.4); }
    .g-body { padding: .85rem 1rem 1rem; display:flex; flex-direction:column; gap:.45rem; flex:1; }
    .g-body h4 { margin:0; font: 800 1.35rem/1.25 var(--font-title); }
    .g-body h4 a { color: var(--text); text-decoration:none; }
    .tagline { margin:0; color: #d9d3e8; line-height:1.55; font-size:.95rem; display:-webkit-box; -webkit-line-clamp:2; -webkit-box-orient:vertical; overflow:hidden; }
    .meta { margin:0; color: var(--muted); font-size:.88rem; display:flex; flex-wrap:wrap; gap:.3rem; align-items:center; }
    .price { margin-top:auto; padding-top:.55rem; border-top:1px solid var(--line); display:flex; flex-wrap:wrap; align-items:baseline; gap: 0 .6rem; }
    .price b { font-size:1.65rem; color: var(--gold-2); }
    .price s { color: var(--muted); font-size:1.05rem; }
    .price small { flex-basis:100%; color: var(--muted); font-size:.82rem; }
    .buy { width:100%; min-height: 50px; font-size:1.12rem; font-weight:800; margin-top:.35rem; }
    .skeleton { min-height: 340px; background: linear-gradient(100deg, #10183a 30%, #1a2550 50%, #10183a 70%) 0 0 / 300% 100%; animation: shimmer 1.4s linear infinite; }

    /* 5 — coupon */
    .coupon-area { max-width: 660px; margin: 0 auto 1.6rem; padding: 1.1rem clamp(.9rem, 3vw, 1.6rem); border-radius: 20px; scroll-margin-top: 12px;
      background: linear-gradient(180deg, rgba(255,214,120,.15), rgba(255,214,120,.04)); border: 2px dashed rgba(240,200,110,.8);
      box-shadow: 0 0 34px rgba(224,185,92,.22) inset; animation: grow .7s cubic-bezier(.2,.9,.3,1.2) both .3s; }
    .coupon-lead { margin: 0 0 .4rem; font-size: clamp(1.1rem, 3.4vw, 1.35rem); font-weight:800; }
    .coupon-lead bdi { color: var(--gold-2); }

    /* 6 — trust */
    .trust { display:grid; grid-template-columns: repeat(3, 1fr); gap:.7rem; margin: 0 0 1.4rem; text-align:right; }
    .promise { display:flex; gap:.6rem; align-items:flex-start; padding:.8rem .9rem; border-radius:14px; background: rgba(255,255,255,.04); border:1px solid var(--line); }
    .promise span { font-size:1.5rem; line-height:1; }
    .promise p { margin:0; line-height:1.5; color: #d9d3e8; font-size:.93rem; }
    .promise b { display:block; color: var(--text); font-size:1rem; }

    .final { padding: 1rem 0 .2rem; border-top: 1px solid var(--line); }
    .final-line { font: 800 clamp(1.15rem, 3.6vw, 1.45rem)/1.4 var(--font-title); color: var(--gold-2); margin: 0 0 .7rem; }

    @keyframes fade { from { opacity:0 } }
    @keyframes rise { from { opacity:0; transform: translateY(18px) } }
    @keyframes grow { from { opacity:0; transform: scale(.92) } }
    @keyframes settle { from { transform: scale(1.18) } }
    @keyframes sweep { from { background-position: 100% 0 } to { background-position: 0 0 } }
    @keyframes breathe { 50% { opacity:.65; transform: translate(-50%, -50%) scale(1.06); } }
    @keyframes flicker { 0% { transform: scale(1, 1) rotate(-2deg) } 50% { transform: scale(.92, 1.08) rotate(2deg) } 100% { transform: scale(1.04, .95) rotate(-1deg) } }
    @keyframes float { 0% { opacity:0; transform: translateY(10px) } 30% { opacity:.9 } 100% { opacity:0; transform: translateY(-46px) } }
    @keyframes bob { 50% { transform: translateY(-4px) } }
    @keyframes shimmer { to { background-position: -300% 0 } }
    @keyframes turn-h { to { transform: rotate(calc(var(--h) + 360deg)) } }
    @keyframes turn-m { to { transform: rotate(calc(var(--m) + 360deg)) } }
    @keyframes turn-s { to { transform: rotate(calc(var(--s) + 360deg)) } }
    @keyframes halo { 50% { opacity:.45 } }

    @media (max-width: 700px) {
      .steps { grid-template-columns: 1fr; gap:.45rem; }
      .steps li { flex-direction:row; text-align:right; padding:.55rem .8rem; gap:.7rem; }
      .steps li::before { display:none; }
      .steps svg { width:34px; height:34px; flex:none; }
      .trust { grid-template-columns: 1fr; }
      .menorah { width: 96px; opacity:.2; bottom: auto; top: 6px; }
      .clock { width: 62vw; top: 30%; }
      .hero-cta .btn, .final .btn { flex: 1 1 100%; }
      .spark:nth-of-type(n+10) { display:none; }
    }
    @media (prefers-reduced-motion: reduce) {
      *, .hero, .headline, .sub, .steps li, .steps svg, .game, .cover img, .coupon-area, .glow, .flame, .halo, .hand { animation: none !important; transition: none !important; }
      .headline { background-position: 0 0; }
      .spark { display:none; }
    }
  `],
})
export class HanukkahCampaignComponent implements OnInit, AfterViewInit, OnDestroy {
  /** The games that can be bought now (the page's list); null while loading. */
  products = input<Product[] | null>(null);
  /** The discount to show on the cards (the coupon's, or the one the coupon form offers); null = no coupon to offer. */
  percent = input<number | null>(null);
  /** The coupon was issued and can be used now (otherwise it is offered by the form below). */
  couponReady = input(false);
  hanukkah = input<HanukkahInfo | null>(null);
  seconds = input<number | null>(null);
  /** The 3D portal is behind this screen ("חזרה לפורטל"). */
  canReturn = input(false);
  /** Open on the games (a visitor coming back from a game's page). */
  focusGames = input(false);

  picked = output<CampaignPick>();
  back = output<void>();

  private host = inject<ElementRef<HTMLElement>>(ElementRef);
  private cards = viewChildren<ElementRef<HTMLElement>>('card');
  private observer?: IntersectionObserver;
  private seen = new Set<string>();
  private focused = false;

  readonly players = playersLabel;
  festive = computed(() => {
    const h = this.hanukkah();
    return !!h?.enabled && h.phase !== 'after';
  });
  groupLine = computed(() => {
    const list = this.products() ?? [];
    const max = list.reduce((m, p) => Math.max(m, p.maxPlayers || 0), 0);
    return max > 1 ? `רכישה אחת לכל הקבוצה – עד ${max} משתתפים, כל אחד מהמכשיר שלו.` : 'רכישה אחת לכל הקבוצה, כל אחד מהמכשיר שלו.';
  });

  /** The clock's hands at the real time when the screen opened (then they keep turning on their own). */
  readonly angles = (() => {
    const d = new Date();
    const s = d.getSeconds(), m = d.getMinutes() + s / 60, h = (d.getHours() % 12) + m / 60;
    return { h: h * 30, m: m * 6, s: s * 6 };
  })();
  readonly ticks = Array.from({ length: 60 }, (_, i) => ({ i, big: i % 5 === 0 }));
  readonly numerals = ['XII', 'III', 'VI', 'IX'].map((label, k) => {
    const a = (k * 90 - 90) * (Math.PI / 180);
    return { label, x: 100 + 64 * Math.cos(a), y: 100 + 64 * Math.sin(a) };
  });
  /** Nine candles, the shammash in the middle and higher; lit as the night of the holiday (all of them before it). */
  candles = computed(() => {
    const night = this.nightOfHanukkah();
    return Array.from({ length: 9 }, (_, i) => {
      const shammash = i === 4;
      // during the holiday: the shammash and the candles of tonight; before it all of them glow softly
      const order = i < 4 ? i + 1 : i;
      const lit = shammash || night === null || order <= night;
      return { i, x: 38 + i * 28, top: shammash ? 46 : 64, lit, delay: (i * 0.37) % 1.4 };
    });
  });
  readonly sparks = Array.from({ length: 16 }, (_, i) => ({
    x: (i * 37 + 11) % 100, y: 20 + ((i * 53) % 70), delay: (i * 0.61) % 7, duration: 6 + (i % 4), size: 2 + (i % 3),
  }));

  constructor() {
    effect(() => {
      // new cards (the list arrives after the screen): counted when half of each is on the screen
      for (const c of this.cards()) this.observer?.observe(c.nativeElement);
    });
    effect(() => {
      // coming back from a game's page: straight to the games once they are in
      if (this.focusGames() && this.products()?.length && !this.focused) {
        this.focused = true;
        setTimeout(() => this.scrollTo('games', 'auto'), 60);
      }
    });
  }

  ngOnInit() {
    demoTrack('hanukkah_promo_view');
  }

  ngAfterViewInit() {
    if (typeof IntersectionObserver !== 'function') return;
    this.observer = new IntersectionObserver((entries) => {
      for (const e of entries) {
        const id = (e.target as HTMLElement).dataset['id'];
        if (!e.isIntersecting || !id || this.seen.has(id)) continue;
        this.seen.add(id);
        demoTrack('game_card_view', id);
        this.observer?.unobserve(e.target);
      }
    }, { threshold: 0.5 });
    for (const c of this.cards()) this.observer.observe(c.nativeElement);
  }

  regular(p: Product) {
    return formatPrice(p) ?? '';
  }

  /** The price with the percent, or null when there is nothing to take off (no coupon, a free game, no price). */
  discounted(p: Product): string | null {
    const d = this.percent();
    if (!d || p.isFree || p.price == null || !(p.price > MINIMUM_CHARGE)) return null;
    const final = couponPrice(p.price, d);
    return final < p.price ? formatAmount(final, p.currency) : null;
  }

  pick(product: Product, via: CampaignPick['via']) {
    this.picked.emit({ product, via });
  }

  scrollTo(part: 'games' | 'coupon', behavior: ScrollBehavior = 'smooth') {
    const el = this.host.nativeElement.querySelector<HTMLElement>(part === 'games' ? '#campaign-games' : '#campaign-coupon');
    if (!el) return;
    const reduced = typeof matchMedia === 'function' && matchMedia('(prefers-reduced-motion: reduce)').matches;
    // the layout position (offsets ignore the entrance animation's scale, which would throw scrollIntoView off)
    let scroller = el.parentElement;
    while (scroller && !/(auto|scroll)/.test(getComputedStyle(scroller).overflowY)) scroller = scroller.parentElement;
    let top = 0;
    let node: HTMLElement | null = el;
    while (node && node !== scroller && scroller?.contains(node)) {
      top += node.offsetTop;
      node = node.offsetParent as HTMLElement | null;
    }
    if (scroller && node === scroller) scroller.scrollTo({ top: Math.max(0, top - 12), behavior: reduced ? 'auto' : behavior });
    else el.scrollIntoView({ behavior: reduced ? 'auto' : behavior, block: 'start' });
  }

  duration(s: number) {
    const m = Math.floor(s / 60);
    const sec = s % 60;
    return m ? `${m}:${String(sec).padStart(2, '0')} דקות` : `${sec} שניות`;
  }

  /** Which night of Hanukkah it is now (1–8), or null outside the holiday. */
  private nightOfHanukkah(): number | null {
    const h = this.hanukkah();
    if (!h || h.phase !== 'during') return null;
    const night = Math.floor((Date.now() - Date.parse(h.startsAt)) / 86400000) + 1;
    return Math.min(8, Math.max(1, night));
  }

  ngOnDestroy() {
    this.observer?.disconnect();
  }
}
