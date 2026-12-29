import { Injectable } from '@angular/core';
import { CouponQuote, FaqEntryView, OrderView, Product, ScenarioContent, ScenarioSummary, TreasureView } from './models';

export class ApiError extends Error {
  constructor(public code: string, message: string) {
    super(message);
  }
}

/** The personal-link form's answer: the visitor's own link and whether the email went out (never purchase data). */
export interface ReferralReply {
  ok: boolean;
  code: string;
  message: string;
  token?: string;
  url?: string;
  firstName?: string;
  existing?: boolean;
  emailStatus?: 'sent' | 'failed' | 'uncertain' | 'not-configured' | null;
  emailMessage?: string | null;
}

/** The "friend brings a friend" campaign texts (from the server's content file). */
export interface Campaign {
  enabled: boolean; title: string; prize: string; lead: string; body: string; drawLabel: string; drawDate: string; buttonLabel: string;
  popupTitle: string; popupBody: string; popupCreateLabel: string; popupLaterLabel: string;
  /** The exact moment of the draw (ISO with its offset) and the server's time when this was read, for the countdown. */
  drawAt?: string | null; serverNow?: string;
  /** Which message the site shows now: "raffle", "gift" (the "every 3 purchases = a game" promo) or null. */
  showing?: 'raffle' | 'gift' | null;
  /** The gift promo: how many purchases earn one game (3). Set only when it is the message shown. */
  every?: number;
}

/** The gift promo as the server sends it (inside /api/campaign while it is on). */
interface GiftTexts {
  every: number; title: string; prize: string; lead: string; body: string; buttonLabel: string;
  popupTitle: string; popupBody: string; popupCreateLabel: string; popupLaterLabel: string;
}

/**
 * The message the site shows, in one shape for the banner, the popup and the pages: the raffle as it is, or — once the
 * raffle is off and the gift promo is on — the gift promo's texts with no draw date or countdown.
 */
export function shownCampaign(raw: Campaign & { gift?: GiftTexts | null }): Campaign {
  const { gift, ...c } = raw;
  if (c.showing !== 'gift' || !gift) return c;
  return { ...c, ...gift, enabled: true, drawLabel: '', drawDate: '', drawAt: null };
}

/** The visitor's own personal link, remembered in this browser after it was created (shown again in the campaign popup). */
export const myLinkStore = {
  get(): string | null {
    try { return localStorage.getItem('px_my_link'); } catch { return null; }
  },
  set(url: string) {
    try { localStorage.setItem('px_my_link', url); } catch { /* private mode: nothing to remember */ }
  },
};

/** "Try again in 23 minutes", from a Retry-After header in seconds. */
export function waitMessage(retryAfter: string | null): string {
  const s = Number(retryAfter);
  if (!Number.isFinite(s) || s <= 0) return 'יותר מדי ניסיונות בזמן קצר. נסו שוב בעוד כמה דקות.';
  const m = Math.ceil(s / 60);
  const when = s < 60 ? 'בעוד פחות מדקה' : m === 1 ? 'בעוד דקה' : m === 2 ? 'בעוד שתי דקות' : m >= 60 ? 'בעוד שעה' : `בעוד ${m} דקות`;
  return `יותר מדי ניסיונות בזמן קצר. נסו שוב ${when}.`;
}

export interface RoomInfo {
  code: string;
  scenarioId: string;
  scenarioName: string;
  phase: string;
  playerCount: number;
  maxPlayers: number;
  canJoin: boolean;
  /** Why the game is closed (refunded or an old game), when it is. */
  closedMessage?: string | null;
}

@Injectable({ providedIn: 'root' })
export class ApiService {
  private scenarioCache = new Map<string, Promise<ScenarioContent>>();

  private async request<T>(method: string, url: string, body?: unknown, headers?: Record<string, string>): Promise<T> {
    let res: Response;
    try {
      res = await fetch(url, {
        method,
        headers: { ...(body ? { 'Content-Type': 'application/json' } : {}), ...headers },
        body: body ? JSON.stringify(body) : undefined,
      });
    } catch {
      throw new ApiError('network', 'אין חיבור לשרת. בדקו את החיבור לאינטרנט ונסו שוב.');
    }
    const data = await res.json().catch(() => null);
    // the server says how long to wait; without its message, the wait comes from Retry-After (never a fixed "minute")
    if (res.status === 429) throw new ApiError(data?.code ?? 'rate', data?.message ?? waitMessage(res.headers.get('Retry-After')));
    if (!res.ok) throw new ApiError(data?.code ?? 'error', data?.message ?? 'אירעה שגיאה. נסו שוב.');
    return data as T;
  }

  products() {
    return this.request<Product[]>('GET', '/api/products');
  }

  private campaignCache?: Promise<Campaign>;
  campaign() {
    this.campaignCache ??= this.request<Campaign>('GET', '/api/campaign').then(shownCampaign).catch((e) => {
      this.campaignCache = undefined;
      throw e;
    });
    return this.campaignCache;
  }

  createReferral(body: { firstName: string; lastName: string; email: string; marketingConsent: boolean; acceptTerms: boolean }) {
    return this.request<ReferralReply>('POST', '/api/referrals', body);
  }

  resendReferral(token: string) {
    return this.request<ReferralReply>('POST', '/api/referrals/resend', { token });
  }

  product(id: string) {
    return this.request<Product>('GET', `/api/products/${encodeURIComponent(id)}`);
  }

  scenarios() {
    return this.request<ScenarioSummary[]>('GET', '/api/scenarios');
  }

  scenario(id: string) {
    if (!this.scenarioCache.has(id)) {
      const p = this.request<ScenarioContent>('GET', `/api/scenarios/${encodeURIComponent(id)}`);
      p.catch(() => this.scenarioCache.delete(id));
      this.scenarioCache.set(id, p);
    }
    return this.scenarioCache.get(id)!;
  }

  /** Guest checkout: the server reads the price from the catalog; the browser only names the product. */
  createOrder(productId: string, email: string | null, couponCode?: string | null) {
    return this.request<{ orderId: string; number: number; accessKey: string; checkoutUrl: string; isTest: boolean; contactPayment?: boolean; price: number; discount: number }>(
      'POST', '/api/orders', { productId, email: email || undefined, couponCode: couponCode || undefined });
  }

  /** Prices a coupon for a product on the server (nothing is reserved until the order is created). */
  checkCoupon(productId: string, code: string) {
    return this.request<CouponQuote>('POST', '/api/coupons/check', { productId, code });
  }

  /** Opens the free trial game: no payment and no account (spec 1.5). */
  freeGame(productId: string) {
    return this.request<{ code: string; hostClaim: string }>('POST', `/api/products/${encodeURIComponent(productId)}/free-game`);
  }

  site() {
    return this.request<SiteInfo>('GET', '/api/site');
  }

  /** The contact window: the server sends it to the site's address, with the visitor's address as Reply-To. */
  contact(body: { name: string; email: string; message: string; website?: string }) {
    return this.request<{ ok: boolean; message: string }>('POST', '/api/contact', body);
  }

  /** "Contact" payment mode: the server emails the request to the site, with the order's details from its own records. */
  paymentRequest(id: string, key: string, body: { name: string; email: string; phone?: string; method: string; message?: string; website?: string }) {
    return this.request<{ ok: boolean; message: string }>('POST', `/api/orders/${encodeURIComponent(id)}/payment-request`, body, { 'X-Order-Key': key });
  }

  /** End-of-game choices; the seat token goes in the body (or the game's seat cookie), never in the URL. */
  resultsEmail(code: string, body: { token: string | null; sendResults: boolean; email: string | null; marketingConsent: boolean; communityLink: boolean }) {
    return this.request<EndOfGameReply>('POST', `/api/rooms/${encodeURIComponent(code)}/results-email`, body);
  }

  unsubscribe(token: string) {
    return this.request<{ ok: boolean; message: string }>('POST', '/api/unsubscribe', { token });
  }

  faq() {
    return this.request<FaqEntryView[]>('GET', '/api/faq');
  }

  order(id: string, key: string) {
    return this.request<OrderView>('GET', `/api/orders/${encodeURIComponent(id)}`, undefined, { 'X-Order-Key': key });
  }

  openGame(id: string, key: string) {
    return this.request<{ code: string; hostClaim?: string | null; existing: boolean }>(
      'POST', `/api/orders/${encodeURIComponent(id)}/game`, undefined, { 'X-Order-Key': key });
  }

  /** After the provider's page: the server asks the provider itself. The payment number from the address is only a hint. */
  paymentCheck(id: string, key: string, paymentId: string | null) {
    return this.request<OrderView>('POST', `/api/orders/${encodeURIComponent(id)}/payment-check`, { paymentId }, { 'X-Order-Key': key });
  }

  /** The order's treasure chest (drawn once by the server, after the payment was confirmed). */
  treasure(id: string, key: string) {
    return this.request<TreasureView>('GET', `/api/orders/${encodeURIComponent(id)}/treasure`, undefined, { 'X-Order-Key': key });
  }

  /** Opens the chest; a coupon prize needs an address to be bound to when the order has none. Opening again only shows it again. */
  revealTreasure(id: string, key: string, email: string | null) {
    return this.request<TreasureView>('POST', `/api/orders/${encodeURIComponent(id)}/treasure/reveal`, { email }, { 'X-Order-Key': key });
  }

  openTreasureGame(id: string, key: string) {
    return this.request<{ code: string; hostClaim?: string | null; existing: boolean }>(
      'POST', `/api/orders/${encodeURIComponent(id)}/treasure/game`, undefined, { 'X-Order-Key': key });
  }

  paymentCancelled(id: string, key: string) {
    return this.request<OrderView>('POST', `/api/orders/${encodeURIComponent(id)}/payment-cancelled`, undefined, { 'X-Order-Key': key });
  }

  sandboxCheckout(session: string) {
    return this.request<{ number: number; productName: string; amount: number; currency: string; status: string; orderId: string }>(
      'GET', `/api/sandbox/checkout/${encodeURIComponent(session)}`);
  }

  sandboxPay(session: string, outcome: 'approve' | 'decline' | 'cancel') {
    return this.request<{ result: string; returnUrl: string }>('POST', `/api/sandbox/checkout/${encodeURIComponent(session)}`, { outcome });
  }

  /** A seat this browser already holds in the game (from its HttpOnly cookie) — to come back as the same participant. */
  seat(code: string) {
    return this.request<{ seat?: { roomId: string; playerId: string; nickname: string; characterId: string; status: string; canReturn: boolean; isHost: boolean } | null }>(
      'GET', `/api/rooms/${encodeURIComponent(code)}/seat`);
  }

  room(code: string) {
    return this.request<RoomInfo>('GET', `/api/rooms/${encodeURIComponent(code)}`);
  }

  join(code: string, nickname: string, characterId: string, appearance: object, hostClaim?: string | null) {
    return this.request<{ playerId: string; token: string; roomId: string }>('POST', `/api/rooms/${encodeURIComponent(code)}/players`, {
      nickname,
      characterId,
      appearance: JSON.stringify(appearance),
      hostClaim: hostClaim ?? undefined,
    });
  }
}

/** Per-tab session (sessionStorage) so several tabs can be different players and a refresh reconnects. */
/** Public site details (GET /api/site): the one contact address and the end-of-game options this server offers. */
export interface SiteInfo {
  contactEmail: string;
  resultsEmail: boolean;
  communityGroup: boolean;
  consentText: string;
  consentVersion: string;
  /** Business rule: results are emailed only together with explicit marketing consent (and why, in Hebrew). */
  resultsRequireConsent?: boolean;
  resultsConsentMessage?: string | null;
  /** The payment is arranged by contact instead of on a payment page. */
  contactPayment?: boolean;
  /** The treasure chest is switched on (the admin's setting): the site shows its promotion only then. */
  treasureChest?: boolean;
}

export interface EndOfGameReply {
  ok: boolean;
  code: string;
  message: string;
  resultsStatus?: 'sent' | 'pending' | 'failed' | 'uncertain' | null;
  consentRecorded: boolean;
  communityGroupUrl?: string | null;
}

export interface StoredSession {
  code: string;
  roomId: string;
  playerId: string;
  /** The token this tab received when it joined; absent when the tab returned through the seat cookie. */
  token?: string;
}

const SESSION_KEY = 'portalx.session';

export const sessionStore = {
  get(): StoredSession | null {
    try {
      const raw = sessionStorage.getItem(SESSION_KEY);
      return raw ? (JSON.parse(raw) as StoredSession) : null;
    } catch {
      return null;
    }
  },
  set(s: StoredSession) {
    try {
      sessionStorage.setItem(SESSION_KEY, JSON.stringify(s));
    } catch {}
  },
  clear() {
    try {
      sessionStorage.removeItem(SESSION_KEY);
    } catch {}
  },
  hostClaim(code: string): string | null {
    try {
      return sessionStorage.getItem('portalx.host.' + code);
    } catch {
      return null;
    }
  },
  setHostClaim(code: string, claim: string) {
    try {
      sessionStorage.setItem('portalx.host.' + code, claim);
    } catch {}
  },
};

/** The buyer's orders on this device (localStorage, so they survive closing the tab). The key is the only proof of purchase. */
export interface StoredOrder {
  orderId: string;
  key: string;
  productId: string;
  productName: string;
  createdAt: string;
}

const ORDERS_KEY = 'portalx.orders';

export const orderStore = {
  all(): StoredOrder[] {
    try {
      const raw = localStorage.getItem(ORDERS_KEY);
      return raw ? (JSON.parse(raw) as StoredOrder[]) : [];
    } catch {
      return [];
    }
  },
  get(orderId: string): StoredOrder | null {
    return this.all().find((o) => o.orderId === orderId) ?? null;
  },
  save(o: StoredOrder) {
    try {
      const rest = this.all().filter((x) => x.orderId !== o.orderId);
      localStorage.setItem(ORDERS_KEY, JSON.stringify([o, ...rest].slice(0, 20)));
    } catch {}
  },
  remove(orderId: string) {
    try {
      localStorage.setItem(ORDERS_KEY, JSON.stringify(this.all().filter((x) => x.orderId !== orderId)));
    } catch {}
  },
};
