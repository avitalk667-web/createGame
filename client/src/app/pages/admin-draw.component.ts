import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { AdminApiService, DrawEntry, DrawList } from '../core/admin-api.service';

/**
 * The "draw" tab (admin only), with two parts that read the same purchases:
 * - the "3 purchases = a game" promo: for each personal link, the purchases counted since the promo started, the gifts
 *   earned (one for every full 3), the gifts already given, what is left, and a button that marks the next gift as given
 *   (the game itself is given by hand; the mark stops it from being given twice);
 * - the draw: one ticket for every purchase through a personal link that was really paid and is still paid — not a
 *   test, not the owner's own purchase, not a free game. Each ticket shows the order it came from.
 * Nothing here is shown on the public site.
 */
@Component({
  selector: 'px-admin-draw',
  imports: [DatePipe],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    @if (error()) { <p class="msg-box">{{ error() }}</p> }
    @if (done()) { <p class="msg-box ok">{{ done() }}</p> }
    @if (draw(); as d) {
      <section class="section" aria-labelledby="gift-title">
        <div class="bar">
          <h2 id="gift-title">🎁 מתנות חבר מביא חבר — כל {{ d.gift.every }} רכישות = משחק במתנה</h2>
          <span class="st" [class.on]="d.gift.enabled">{{ d.gift.enabled ? 'המבצע פעיל באתר' : 'המבצע כבוי באתר' }}</span>
        </div>
        <div class="cards">
          <div class="stat card"><span>רכישות במבצע</span><b>{{ d.gift.purchases }}</b><small>דרך קישורים אישיים{{ d.gift.startsAt ? ', מ־' + (d.gift.startsAt | date: 'd.M.yy HH:mm') : '' }}</small></div>
          <div class="stat card"><span>מתנות שהגיעו</span><b>{{ d.gift.earned }}</b><small>מתנה אחת לכל {{ d.gift.every }} רכישות של אותו קישור</small></div>
          <div class="stat card"><span>מתנות שניתנו</span><b>{{ d.gift.given }}</b><small>סומנו כאן כניתנו</small></div>
          <div class="stat card accent"><span>מחכות למימוש</span><b>{{ d.gift.left }}</b><small>מתנות שעוד צריך לתת</small></div>
        </div>
        <div class="table-wrap">
          <table>
            <thead><tr><th>שם</th><th>מייל</th><th>רכישות במבצע</th><th>זכאות</th><th>ניתנו</th><th>יתרה</th><th>פעולה</th></tr></thead>
            <tbody>
              @for (e of giftRows(); track e.linkId) {
                <tr [class.waiting]="e.giftsLeft > 0">
                  <td>{{ e.firstName }} {{ e.lastName }}@if (e.status !== 'active') { <span class="st">מושבת</span> }</td>
                  <td dir="ltr">{{ e.email }}</td>
                  <td><b>{{ e.giftPurchases }}</b>@if (e.giftsLeft === 0) { <small class="muted"> · עוד {{ toNext(e, d.gift.every) }} למתנה הבאה</small> }</td>
                  <td>{{ e.giftsEarned }}</td>
                  <td class="wrap">{{ e.giftsGiven }}
                    @for (g of e.giftList ?? []; track g.sequence) {
                      <span class="ticket" [title]="'סומן על ידי ' + g.givenBy">#{{ g.sequence }} · {{ g.givenAt | date: 'd.M.yy' }}@if (g.note) { · {{ g.note }} }</span>
                    }
                  </td>
                  <td><b [class.gold]="e.giftsLeft > 0">{{ e.giftsLeft }}</b></td>
                  <td class="actions">
                    @if (e.giftsLeft > 0) {
                      <button class="btn small primary" type="button" [disabled]="busy()" (click)="give(e)">סימון מתנה כניתנה</button>
                    }
                    @if (e.giftsGiven > 0) {
                      <button class="btn small ghost" type="button" [disabled]="busy()" (click)="undo(e)">ביטול הסימון האחרון</button>
                    }
                  </td>
                </tr>
              } @empty { <tr><td colspan="7" class="muted">עדיין אין רכישות במבצע. רכישה נספרת רק אחרי תשלום בפועל דרך קישור אישי.</td></tr> }
            </tbody>
          </table>
        </div>
        <p class="note">נספרות אותן רכישות שמזכות בכרטיס הגרלה (שולמו בפועל, לא הוחזרו, לא רכישת בדיקה ולא רכישה של בעל הקישור עצמו), ששולמו מתחילת המבצע.
          את המשחק עצמו נותנים ידנית; הסימון כאן רק מתעד שהמתנה ניתנה, כך שאי אפשר לסמן את אותה מתנה פעמיים.
          אם רכישה הוחזרה אחרי שמתנה ניתנה, היתרה לא יורדת מתחת לאפס.</p>
      </section>

      <section class="section" aria-labelledby="draw-title">
        <div class="bar"><h2 id="draw-title">🎟️ {{ d.campaign.title || 'ההגרלה' }}</h2>
          <button class="btn small" type="button" (click)="load()">רענון</button></div>
        <div class="cards">
          <div class="stat card"><span>כרטיסי הגרלה</span><b>{{ d.totalTickets }}</b><small>כרטיס אחד לכל רכישה ששולמה דרך קישור אישי</small></div>
          <div class="stat card"><span>משתתפים בהגרלה</span><b>{{ d.participants }}</b><small>בעלי קישור עם כרטיס אחד לפחות</small></div>
          <div class="stat card"><span>הפרס</span><b class="date">{{ d.campaign.prize }}</b><small>{{ d.campaign.drawDate }}</small></div>
        </div>
        <p class="muted small">הכרטיסים מחושבים מההזמנות עצמן בכל טעינה, ולכן רכישה שהוחזרה מאבדת את הכרטיס שלה.</p>
        <div class="table-wrap">
          <table>
            <thead><tr><th>שם</th><th>מייל</th><th>כרטיסים</th><th>סטטוס הקישור</th><th>הרכישות שמהן נוצרו הכרטיסים</th></tr></thead>
            <tbody>
              @for (e of ticketRows(); track e.linkId) {
                <tr>
                  <td>{{ e.firstName }} {{ e.lastName }}</td><td dir="ltr">{{ e.email }}</td><td><b>{{ e.tickets }}</b></td>
                  <td>{{ e.status === 'active' ? 'פעיל' : 'מושבת' }}</td>
                  <td class="wrap">
                    @for (t of e.ticketList; track t.orderNumber) {
                      <span class="ticket">#{{ t.orderNumber }} · {{ t.productName }} · {{ t.paidAt | date: 'd.M.yy' }}</span>
                    }
                  </td>
                </tr>
              } @empty { <tr><td colspan="5" class="muted">עדיין אין כרטיסי הגרלה. כרטיס נוצר רק אחרי רכישה ששולמה בפועל דרך קישור אישי.</td></tr> }
            </tbody>
          </table>
        </div>
        <p class="note">לא מזכים בכרטיס: רכישת בדיקה, תשלום שנכשל או בוטל, רכישה שהוחזרה, רכישה של בעל הקישור עצמו, ופתיחת משחק חינמי.
          התראת תשלום שמגיעה פעמיים אינה יוצרת כרטיס נוסף, כי כל כרטיס קשור להזמנה אחת.</p>
      </section>
    } @else if (!error()) {
      <p class="loading">טוענים...</p>
    }
  `,
  styles: [`
    /* cards, sections, tables and headings come from the admin theme (src/admin-theme.scss) */
    .cards { margin-bottom:1rem; }
    td.wrap { white-space:normal; min-width:220px; }
    td.actions { white-space:nowrap; }
    td.actions .btn + .btn { margin-inline-start:.35rem; }
    .ticket { display:inline-block; margin:.1rem .25rem; padding:.05rem .5rem; border:1px solid var(--line); border-radius:999px; font-size:.8rem; }
    .small { font-size:.8rem; }
    .st.on { border-color:rgba(63,191,106,.55); color:#bff0cf; }
    tr.waiting td { background:rgba(246,215,141,.06); }
    b.gold { color:var(--gold-2); }
  `],
})
export class AdminDrawComponent {
  private api = inject(AdminApiService);
  draw = signal<DrawList | null>(null);
  error = signal<string | null>(null);
  done = signal<string | null>(null);
  busy = signal(false);

  /** The gift table: links with a purchase in the promo or a gift already given; those waiting for a gift first. */
  giftRows = computed(() => (this.draw()?.entries ?? [])
    .filter((e) => e.giftPurchases > 0 || e.giftsGiven > 0)
    .sort((a, b) => b.giftsLeft - a.giftsLeft || b.giftPurchases - a.giftPurchases || a.firstName.localeCompare(b.firstName, 'he')));
  /** The draw table: links with at least one ticket (as before). */
  ticketRows = computed(() => (this.draw()?.entries ?? []).filter((e) => e.tickets > 0));

  constructor() {
    // entering the tab may show what was read in the last minute; the refresh button always asks the server
    this.load(true);
  }

  async load(cached = false) {
    this.error.set(null);
    try {
      this.draw.set(await (cached ? this.api.cached() : this.api).draw());
    } catch (e: any) {
      this.error.set(e.message);
    }
  }

  /** How many more purchases the link needs for its next gift. */
  toNext(e: DrawEntry, every: number) {
    return every - (e.giftPurchases % every);
  }

  async give(e: DrawEntry) {
    const sequence = e.giftsGiven + 1;
    const name = `${e.firstName} ${e.lastName}`.trim();
    const note = prompt(`לסמן שהמתנה מס׳ ${sequence} של ${name} ניתנה?\n\nאפשר לכתוב איזה משחק ניתן (לא חובה), ואז ללחוץ אישור.`, '');
    if (note === null) return;
    await this.act(() => this.api.giveGift(e.linkId, sequence, note), `המתנה מס׳ ${sequence} של ${name} סומנה כניתנה.`);
  }

  async undo(e: DrawEntry) {
    const sequence = e.giftsGiven;
    const name = `${e.firstName} ${e.lastName}`.trim();
    if (!confirm(`לבטל את הסימון של המתנה מס׳ ${sequence} של ${name}?\nהמתנה תחזור ליתרה שמחכה למימוש.`)) return;
    await this.act(() => this.api.undoGift(e.linkId, sequence), `הסימון של המתנה מס׳ ${sequence} של ${name} בוטל.`);
  }

  /** Runs one change, then always reads the list again from the server (also after a "changed" answer). */
  private async act(run: () => Promise<unknown>, ok: string) {
    this.busy.set(true);
    this.done.set(null);
    let failed: string | null = null;
    try {
      await run();
    } catch (err: any) {
      failed = err.message;
    }
    await this.load();
    if (failed) this.error.set(failed);
    else this.done.set(ok);
    this.busy.set(false);
  }
}
