import { ChangeDetectionStrategy, Component, effect, inject, input, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { ApiService, orderStore } from '../core/api.service';
import { CouponQuote, Product } from '../core/models';
import { SiteService } from '../core/site.service';

/** What the game page passes on: kept in the history entry, so a refresh keeps it and the address stays clean. */
export interface PaymentRequestState {
  email?: string;
  coupon?: string;
  /** An order that was already opened (the payment mode changed while the game page was open). */
  orderId?: string;
}

/**
 * /payment-request/:productId — "contact" payment mode: the buyer leaves details, the server emails them to the site
 * with the order's number, and the payment itself (Bit, bank transfer...) is arranged in person.
 */
@Component({
  selector: 'px-payment-request',
  imports: [RouterLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <main>
      <a [routerLink]="['/games', productId()]" class="back">‹ חזרה למשחק</a>
      <section class="card">
        @if (loading()) {
          <p class="muted">טוענים את פרטי ההזמנה...</p>
        } @else if (!product()) {
          <h1>המשחק לא נמצא</h1>
          @if (error()) { <p class="error" role="alert">{{ error() }}</p> }
          <a class="btn primary" routerLink="/">לכל המשחקים</a>
        } @else if (sent()) {
          <h1>הפנייה נשלחה</h1>
          <p class="done" role="status">{{ sent() }}</p>
          <p>מספר ההזמנה שלכם: <b>{{ number() }}</b>. אחרי שהתשלום יתקבל, קוד המשחק יופיע בעמוד ההזמנה.</p>
          <a class="btn primary big" [routerLink]="['/checkout', orderId()]">לעמוד ההזמנה</a>
        } @else {
          <h1>תשלום בתיאום אישי</h1>
          <p class="lead">השאירו פרטים וניצור אתכם קשר לתיאום התשלום בדרך שתבחרו. אחרי התשלום תקבלו קוד משחק.</p>
          <dl>
            <dt>משחק</dt><dd>{{ product()!.name }}</dd>
            @if (quote(); as q) { <dt>קופון</dt><dd><span dir="ltr">{{ q.code }}</span> · הנחה של {{ money(q.discount) }}</dd> }
            <dt>סכום לתשלום</dt><dd class="final">{{ money(quote()?.finalPrice ?? product()!.price ?? 0) }}</dd>
          </dl>
          <form (submit)="send($event)" novalidate>
            <div class="field">
              <label for="pr-name">שם <span class="muted">(חובה)</span></label>
              <input id="pr-name" name="name" autocomplete="name" maxlength="80" required [value]="name()" (input)="name.set(val($event))" />
            </div>
            <div class="field">
              <label for="pr-email">מייל <span class="muted">(חובה)</span></label>
              <input id="pr-email" name="email" type="email" dir="ltr" autocomplete="email" maxlength="200" required [value]="email()" (input)="email.set(val($event))" />
            </div>
            <div class="field">
              <label for="pr-phone">טלפון <span class="muted">(רשות, נוח לתשלום בביט)</span></label>
              <input id="pr-phone" name="phone" type="tel" dir="ltr" autocomplete="tel" maxlength="30" [value]="phone()" (input)="phone.set(val($event))" />
            </div>
            <fieldset>
              <legend>אופן התשלום המועדף <span class="muted">(חובה)</span></legend>
              <div class="methods">
                @for (m of METHODS; track m.id) {
                  <label [class.on]="method() === m.id">
                    <input type="radio" name="method" required [value]="m.id" [checked]="method() === m.id" (change)="method.set(m.id)" /> {{ m.label }}
                  </label>
                }
              </div>
            </fieldset>
            <div class="field">
              <label for="pr-msg">הודעה <span class="muted">(רשות)</span></label>
              <textarea id="pr-msg" name="message" rows="3" maxlength="4000" placeholder="כל דבר שחשוב לכם שנדע" [value]="message()" (input)="message.set(val($event))"></textarea>
            </div>
            <!-- people never see this field; a bot that fills it is answered politely and nothing is sent -->
            <input class="trap" name="website" tabindex="-1" autocomplete="off" aria-hidden="true" [value]="website()" (input)="website.set(val($event))" />
            @if (error()) { <p class="error" role="alert">{{ error() }}</p> }
            <button type="submit" class="btn primary big" [disabled]="busy()">{{ busy() ? 'שולחים...' : 'שליחת הפנייה' }}</button>
          </form>
          <p class="alt">אפשר גם לכתוב ישירות: <a [href]="'mailto:' + site.info().contactEmail" dir="ltr">{{ site.info().contactEmail }}</a></p>
        }
      </section>
    </main>
  `,
  styles: [`
    :host { display:block; min-height:100dvh; background: radial-gradient(60rem 30rem at 85% -10%, rgba(224,185,92,.12), transparent 60%), var(--bg); }
    main { max-width:560px; margin:0 auto; padding:16px 16px 48px; }
    .back { display:inline-block; margin-bottom:1rem; }
    h1 { font-family:var(--font-title); color:var(--gold-2); margin:.2rem 0 .6rem; }
    .lead { margin:0 0 1rem; }
    dl { display:grid; grid-template-columns:auto 1fr; gap:.3rem .8rem; margin:0 0 1.2rem; }
    dt { color:var(--muted); } dd { margin:0; }
    .final { font-weight:900; color:var(--gold-2); font-size:1.2rem; }
    form { display:flex; flex-direction:column; gap:.9rem; }
    input, textarea { width:100%; font-family:inherit; font-size:1.02rem; padding:.7em .9em; min-height:48px; border-radius:12px;
      border:1px solid var(--line); background:rgba(0,0,0,.32); color:var(--text); }
    fieldset { border:0; margin:0; padding:0; min-width:0; }
    legend { padding:0; margin-bottom:.35rem; font-weight:700; color:var(--gold-2); }
    .methods { display:grid; grid-template-columns:1fr 1fr; gap:.6rem; }
    .methods label { display:flex; align-items:center; gap:.6rem; min-height:48px; padding:.5em .9em; margin:0; border-radius:12px;
      border:1px solid var(--line); background:rgba(0,0,0,.32); color:var(--text); cursor:pointer; }
    .methods label.on { border-color:var(--gold); background:rgba(224,185,92,.14); }
    .methods label:focus-within { outline:2px solid var(--gold); }
    .methods input { width:20px; height:20px; min-height:0; margin:0; padding:0; flex:none; accent-color:var(--gold); }
    .methods input:focus { outline:none; }
    textarea { resize:vertical; line-height:1.6; }
    input:focus, textarea:focus { outline:2px solid var(--gold); border-color:transparent; }
    textarea::placeholder { color:#8f8aa3; }
    .trap { position:absolute; inset-inline-start:-9999px; width:1px; height:1px; opacity:0; }
    .error { margin:0; }
    .big { font-size:1.1rem; }
    .done { font-weight:700; color:#9be3b4; }
    .alt { margin:1rem 0 0; color:var(--muted); font-size:.86rem; text-align:center; } .alt a { color:var(--gold-2); }
  `],
})
export class PaymentRequestPage {
  private api = inject(ApiService);
  private router = inject(Router);
  site = inject(SiteService);
  productId = input.required<string>();

  product = signal<Product | null>(null);
  quote = signal<CouponQuote | null>(null);
  loading = signal(true);
  name = signal('');
  email = signal('');
  phone = signal('');
  /** The server accepts only these ids. */
  readonly METHODS = [{ id: 'card', label: 'אשראי' }, { id: 'bit', label: 'ביט' }, { id: 'transfer', label: 'העברה בנקאית' }, { id: 'other', label: 'אחר' }];
  method = signal('');
  message = signal('');
  website = signal('');
  busy = signal(false);
  error = signal<string | null>(null);
  sent = signal<string | null>(null);
  /** Kept between tries, so sending again after a failure never opens a second order. */
  orderId = signal<string | null>(null);
  number = signal<number | null>(null);

  constructor() {
    this.site.load();
    effect(() => this.load(this.productId()));
  }

  private async load(id: string) {
    const s = (history.state ?? {}) as PaymentRequestState;
    this.email.set(s.email ?? '');
    try {
      const p = await this.api.product(id);
      if (s.orderId) await this.useOrder(s.orderId);
      else if (s.coupon) {
        // the coupon was valid a moment ago; if it no longer is, the buyer sees why and the full price
        try { this.quote.set(await this.api.checkCoupon(id, s.coupon)); } catch (e: any) { this.error.set(e.message); }
      }
      this.product.set(p);
    } catch (e: any) {
      this.error.set(e.message);
    } finally {
      this.loading.set(false);
    }
  }

  /** An existing order keeps its own frozen price. */
  private async useOrder(id: string) {
    const key = orderStore.get(id)?.key;
    if (!key) return;
    const o = await this.api.order(id, key);
    this.orderId.set(o.id);
    this.number.set(o.number);
    if (o.couponCode && o.discount)
      this.quote.set({ code: o.couponCode, discount: o.discount, originalPrice: o.originalPrice ?? o.price, finalPrice: o.price } as CouponQuote);
  }

  val(e: Event) {
    return (e.target as HTMLInputElement | HTMLTextAreaElement).value;
  }

  money(n: number) {
    return (Number.isInteger(n) ? String(n) : n.toFixed(2)) + ' ₪';
  }

  async send(ev: Event) {
    ev.preventDefault();
    if (this.busy()) return;
    // the same checks as the server's, only to answer at once (and before an order is opened); the server decides
    const name = this.name().trim(), email = this.email().trim();
    if (name.length < 2) return this.error.set('נא לכתוב שם.');
    if (!email) return this.error.set('נא לכתוב כתובת מייל.');
    if (!/^[^\s@]+@[^\s@]+\.[^\s@]{2,}$/.test(email)) return this.error.set('כתובת המייל אינה תקינה.');
    if (!this.method()) return this.error.set('נא לבחור אופן תשלום מועדף.');
    this.error.set(null);
    this.busy.set(true);
    try {
      const p = this.product()!;
      if (!this.orderId()) {
        const o = await this.api.createOrder(p.id, email, this.quote()?.code);
        orderStore.save({ orderId: o.orderId, key: o.accessKey, productId: p.id, productName: p.name, createdAt: new Date().toISOString() });
        // the site went back to payment on the provider's page meanwhile
        if (!o.contactPayment) {
          if (o.checkoutUrl.startsWith('/')) await this.router.navigateByUrl(o.checkoutUrl);
          else window.location.assign(o.checkoutUrl);
          return;
        }
        this.orderId.set(o.orderId);
        this.number.set(o.number);
      }
      const r = await this.api.paymentRequest(this.orderId()!, orderStore.get(this.orderId()!)!.key,
        { name, email, phone: this.phone().trim() || undefined, method: this.method(), message: this.message().trim() || undefined, website: this.website() || undefined });
      this.sent.set(r.message);
    } catch (e: any) {
      this.error.set(e?.message ?? 'לא הצלחנו לשלוח. נסו שוב.');
    } finally {
      this.busy.set(false);
    }
  }
}
