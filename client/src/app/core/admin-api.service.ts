import { Injectable } from '@angular/core';
import { ApiError } from './api.service';
import { adminCache, cachedView } from './admin-cache';

export interface AdminFilters {
  from?: string;
  to?: string;
  productId?: string;
  status?: string;
  access?: string;
  search?: string;
  includeTest?: boolean;
}

export interface Money { gross: number; refunds: number; afterRefunds: number; paidCount: number; refundCount: number }

export interface Dashboard {
  currency: string;
  includesTest: boolean;
  revenue: Money;
  byProduct: { productId: string; name: string; isFree: boolean; money: Money; games: number }[];
  freeGame?: FreeGameReport | null;
  buyersWithEmail: number;
  orders: { pending: number; failed: number; cancelled: number };
  games: {
    opened: number; started: number; completed: number; paidStarted: number; adminFree: number; adminFreeStarted: number; purchasedNotStarted: number;
    freeSample: number; freeSampleStarted: number; freeSampleCompleted: number; freeSamplePlayers: number;
    demo: number; demoStarted: number; demoCompleted: number;
  };
  participants: number;
  testPaidOrders?: number | null;
}

export interface FreeGameReport {
  productId: string; name: string; kind: 'free'; created: number; started: number; notStarted: number; completed: number;
  participants: number; participantsInStarted: number; lastStartedAt?: string | null;
  today: { started: number; completed: number; joined: number };
}

export interface PaymentMode { mode: 'provider' | 'contact'; providerReady: boolean }

export interface AdminOrder {
  id: string; number: number; createdAt: string; email?: string | null; productId: string; productName: string;
  amount: number; originalPrice: number; discount: number; couponCode?: string | null;
  currency: string; status: string; provider: string; transactionId?: string | null; isTest: boolean;
  refundedAmount?: number | null; gameCode?: string | null; players: number; gameStatus?: string | null;
  documentId?: number | null;
  documentNumber?: number | null;
  issue?: string | null;
  verifiedAt?: string | null;
}

export interface AdminGame {
  code: string; productId?: string | null; productName?: string | null; access: string; isTest: boolean; orderNumber?: number | null;
  owner?: string | null; createdAt: string; startedAt?: string | null; endedAt?: string | null; players: number; phase: string; status: string;
  result?: { durationSeconds: number; hintsUsed: number; puzzlesSolved: number; puzzlesTotal: number; completionType: string } | null;
  groupScore?: number | null;
  /** The admin switched this game code off: whoever enters sees that it is not active. */
  disabled?: boolean;
}

export interface AdminProduct {
  id: string; name: string; tagline: string; description: string; coverImage: string; price?: number | null;
  /** Optional struck-through "was" price, display only (the charge is always `price`). */
  previousPrice?: number | null; currency: string;
  status: string; minPlayers: number; maxPlayers: number; scenarioId?: string | null; updatedAt: string; playable: boolean; warnings: string[];
  isFree: boolean; maxPlayersLimit: number;
  /** Purchase availability: the opening date and time in Israel time ("yyyy-MM-dd", "HH:mm"), shown before it, paused. */
  saleDate?: string | null; saleTime?: string | null; saleOpensLabel?: string | null; showBeforeSale: boolean; salePaused: boolean;
  saleState: 'open' | 'scheduled' | 'paused';
}

export interface MailingFilters { search?: string; consent?: string; status?: string; game?: string; from?: string; to?: string; source?: string }

export interface MailingRow {
  email: string; lastResultsRequestAt?: string | null; lastSentAt?: string | null; lastGame?: string | null; lastGameName?: string | null; resultsStatus?: string | null;
  resultsRequests: number; consent: 'active' | 'revoked' | 'pending' | 'none'; consentedAt?: string | null; revokedAt?: string | null;
  consentSource?: string | null; groupLinkRequested: boolean; source?: string | null;
  sources: string[]; firstName?: string | null; lastName?: string | null; referralUrl?: string | null; referralCreatedAt?: string | null; registeredAt?: string | null;
  firstCouponAt?: string | null; coupons: number;
}

/** Personal links (affiliate). Money is per currency and never added across currencies. */
export interface MoneyTotals { currency: string; gross: number; refunds: number; net: number }
export interface ReferralFilters {
  search?: string; status?: string; game?: string; createdFrom?: string; createdTo?: string; paidFrom?: string; paidTo?: string; minPurchases?: string; minNet?: string;
}
export interface ReferralRow {
  id: string; firstName: string; lastName: string; email: string; url: string; createdAt: string; status: 'active' | 'disabled';
  purchases: number; refunded: number; money: MoneyTotals[]; games: { productId: string; name: string; purchases: number }[];
  lastEmailStatus?: string | null; lastEmailAt?: string | null; consent: string;
  /** Entries through the link, and free games opened through it that the players really entered (each game once). */
  visits: number; freeGames: number;
}
export interface ReferralList {
  summary: { links: number; activeLinks: number; purchases: number; refunded: number; money: MoneyTotals[]; visits: number; freeGames: number };
  rows: ReferralRow[];
}
export interface ReferralDetails {
  id: string; firstName: string; lastName: string; email: string; url: string; createdAt: string; status: 'active' | 'disabled'; disabledAt?: string | null;
  lastEmailStatus?: string | null; lastEmailAt?: string | null; emailsSent: number; consent: string; consentAt?: string | null; consentRevokedAt?: string | null;
  purchases: number; money: MoneyTotals[]; commission: { mode: string; enabled: boolean };
  visits: number; freeGames: number; drawTickets: number;
  orders: {
    id: string; number: number; createdAt: string; paidAt?: string | null; productId: string; productName: string; amount: number; currency: string;
    status: string; isTest: boolean; refundedAt?: string | null; refunded: number; referralAttributedAt?: string | null; counted: boolean; excluded?: string | null;
  }[];
}

/** Email setup (Gmail API with OAuth). Never contains a token or a secret. */
export interface EmailSetup {
  configured: boolean; missing: string[]; redirectUri?: string | null; sender: string;
  status: 'connected' | 'needs-reconnect' | 'not-connected'; connected: boolean; needsReconnect: boolean;
  lastError?: string | null; lastErrorAt?: string | null; connectedAt?: string | null; lastSendAt?: string | null; lastTestSentAt?: string | null;
  sendScopeGranted: boolean; siteUrl?: string | null; communityGroup: boolean; communityGroupRejected: boolean;
  resultsPolicy: { requireMarketingConsent: boolean; consentVersion: string; consentText: string; refusedMessage: string };
}

export interface MailingList {
  totals: { customers: number; challengeCustomers: number; tasteCustomers: number; resultsAddresses: number; resultsSent: number; activeSubscribers: number; revokedSubscribers: number; groupLinkRequests: number; referralCreators: number };
  rows: MailingRow[];
}

function mailingQuery(f: MailingFilters) {
  const q = new URLSearchParams();
  for (const [k, v] of Object.entries(f)) if (v) q.set(k, String(v));
  const s = q.toString();
  return s ? '?' + s : '';
}

/** One customer (one normalized address): every way it came in and the whole history of its marketing consent. */
export interface CustomerDetails {
  email: string; consent: "active" | "revoked" | "pending" | "none"; consentedAt?: string | null; revokedAt?: string | null;
  consentSource?: string | null; consentVersion?: string | null; mailable: boolean;
  history: { action: string; source: string; consentVersion?: string | null; at: string }[];
  referral?: { firstName: string; lastName: string; createdAt: string; status: string } | null;
  results: { scenarioId?: string | null; requestedAt: string; status: string; sentAt?: string | null }[];
  groupLinkRequests: number;
  coupons: { code: string; source: string; issuedAt: string; expiresAt?: string | null; status: string }[];
}

export interface FaqRow { id: string; question: string; answer: string; sortOrder: number; published: boolean; createdBy: string; createdAt: string; updatedAt: string }

export interface CouponRow {
  id: string; code: string; name: string; note?: string | null; kind: 'percent' | 'fixed'; value: number;
  products: { id: string; name: string }[]; startsAt?: string | null; endsAt?: string | null; maxRedemptions?: number | null;
  active: boolean; createdAt: string; updatedAt: string; state: 'active' | 'scheduled' | 'expired' | 'disabled';
  redeemed: number; reserved: number; refunded: number; discountGiven: number; paidTotal: number;
}

export interface CouponUse {
  orderNumber?: number | null; productName?: string | null; productId: string; originalPrice: number; discount: number; finalPrice: number;
  redemption: string; orderStatus?: string | null; isTest?: boolean | null; createdAt: string;
}

export interface AuditEntry { id: number; adminName: string; action: string; targetType?: string | null; targetId?: string | null; details: unknown; createdAt: string }

export function filterQuery(f: AdminFilters): string {
  const p = new URLSearchParams();
  for (const [k, v] of Object.entries(f)) {
    if (v === undefined || v === null || v === '' || v === false) continue;
    p.set(k, String(v));
  }
  const s = p.toString();
  return s ? '?' + s : '';
}

/** Admin API. The session is an HttpOnly cookie; every call also sends the admin header the server requires. */
/** The draw (admin only): one ticket for every qualifying purchase through a personal link, kept with its order. */
export interface DrawList {
  campaign: { enabled: boolean; title: string; prize: string; drawDate: string; drawAt?: string | null };
  totalTickets: number; participants: number;
  /** The "3 purchases = a game" promo: totals over all links (purchases counted since it started). */
  gift: { enabled: boolean; every: number; startsAt?: string | null; title: string; purchases: number; earned: number; given: number; left: number };
  entries: DrawEntry[];
}
export interface DrawEntry {
  linkId: string; firstName: string; lastName: string; email: string; status: string; tickets: number;
  ticketList: { orderNumber: number; productName: string; amount: number; currency: string; paidAt?: string | null }[];
  giftPurchases: number; giftsEarned: number; giftsGiven: number; giftsLeft: number;
  giftList: { sequence: number; givenAt: string; givenBy: string; note: string }[] | null;
}

/** One group of the "טעימה מהפורטל" tab (sessions by the day they started). */
export interface TasteGroup { key: string; started: number; completed: number; productClicked: number; purchased: number }
export interface TasteSession {
  id: string; startedAt: string; device: string; variant: string; inspected: number; hints: number; attempts: number; seconds: number | null;
  offer: boolean; product: string | null; checkout: boolean; purchase: string | null; testPurchase: boolean; lastEvent: string; leftPage: boolean; referral: string | null;
}
/** The funnel of the free taste in a range of Israel days (GET /api/admin/taste). */
/** The Hanukkah pre-order campaign on the taste's finish screen (counted once per taste session). */
export interface TasteHanukkahStats {
  completed: number; promoViewed: number; countdownViewed: number; cardsViewed: number; cardClicked: number; ctaClicked: number;
  couponDisplayed: number; couponCopied: number; checkoutStarted: number; purchased: number; revenue: number;
  couponsIssued: number; couponsRedeemed: number;
  rates: { gamesShown: number; click: number; checkout: number; purchase: number; overall: number; redemption: number };
  games: { productId: string; name: string; viewed: number; clicked: number; cta: number }[];
}

export interface TasteStats {
  range: { from: string; to: string; bucket: 'day' | 'week' | 'month' };
  hanukkah?: TasteHanukkahStats;
  funnel: {
    impressions: number; clicks: number; started: number; completed: number; offerViewed: number; productClicked: number;
    checkoutStarted: number; purchased: number; testPurchases: number; revenue: number;
  };
  rates: { click: number; start: number; completion: number; offer: number; product: number; checkout: number; purchase: number; overall: number; hints: number; abandoned: number };
  time: { averageSeconds: number | null; medianSeconds: number | null; averageAttempts: number | null; averageHints: number | null };
  stops: { step: string; count: number }[];
  leftPage: number;
  devices: TasteGroup[];
  variants: TasteGroup[];
  referrals: { name: string; started: number; completed: number; purchased: number }[];
  products: { productId: string; name: string; purchases: number; revenue: number }[];
  series: { start: string; impressions: number; started: number; completed: number; purchased: number }[];
  sessions: TasteSession[];
}

/** One chart group of the statistics: a day, a week from Sunday or a month (Israel time), by its first day. */
export interface StatPoint {
  start: string; revenue: number; purchases: number; gamesOpened: number; gamesStarted: number;
  freeOpened: number; freeStarted: number; participants: number; visits: number;
}
export interface Statistics {
  range: { from: string; to: string; bucket: 'day' | 'week' | 'month' };
  currency: string;
  sales: {
    ordersCreated: number; purchases: number; gross: number; refunds: number; net: number; refundCount: number;
    pending: number; failed: number; cancelled: number; paidGamesOpened: number; paidGamesStarted: number;
  };
  activity: { gamesOpened: number; gamesStarted: number; participants: number; freeOpened: number; freeStarted: number; freeParticipants: number; adminOpened: number };
  byProduct: { productId: string; name: string; isFree: boolean; purchases: number; net: number; opened: number; started: number; participants: number }[];
  referrals: { visits: number; purchases: number; freeGames: number; links: { id: string; name: string; visits: number; purchases: number; freeGames: number }[] };
  series: StatPoint[];
}

@Injectable({ providedIn: 'root' })
export class AdminApiService {
  private preferCache = false;

  /** The same calls, answered from the last minute when possible: only for entering a tab (see admin-cache.ts). */
  cached(): this { return cachedView(this); }

  private request<T>(method: string, url: string, body?: unknown): Promise<T> {
    return adminCache.through(method, url, this.preferCache, () => this.send<T>(method, url, body));
  }

  private async send<T>(method: string, url: string, body?: unknown): Promise<T> {
    let res: Response;
    try {
      res = await fetch(url, {
        method,
        credentials: 'same-origin',
        headers: { 'X-PortalX-Admin': '1', ...(body ? { 'Content-Type': 'application/json' } : {}) },
        body: body ? JSON.stringify(body) : undefined,
      });
    } catch {
      throw new ApiError('network', 'אין חיבור לשרת. בדקו את החיבור לאינטרנט ונסו שוב.');
    }
    if (res.status === 401) throw new ApiError('unauthorized', 'אין הרשאה. יש להתחבר כמנהל.');
    if (res.status === 403) throw new ApiError('forbidden', 'אין הרשאה.');
    const data = await res.json().catch(() => null);
    if (!res.ok) throw new ApiError(data?.code ?? 'error', data?.message ?? 'אירעה שגיאה. נסו שוב.');
    return data as T;
  }

  session() { return this.request<{ admin: boolean; name?: string | null }>('GET', '/api/admin/session'); }
  login(username: string, password: string) { return this.request<{ name: string }>('POST', '/api/admin/login', { username, password }); }
  logout() { return this.request<void>('POST', '/api/admin/logout'); }
  dashboard(f: AdminFilters) { return this.request<Dashboard>('GET', '/api/admin/dashboard' + filterQuery(f)); }
  orders(f: AdminFilters) { return this.request<AdminOrder[]>('GET', '/api/admin/orders' + filterQuery(f)); }
  sumitCheck() { return this.request<{ configured: boolean; providerActive: boolean; connected: boolean; billing: boolean; vatExempt: boolean; organization?: string | null; organizationType?: string | null; paymentsLastDay?: number | null; problem?: string | null }>('POST', '/api/admin/sumit/check'); }
  trialOrder(productId: string) { return this.request<{ orderId: string; accessKey: string; checkoutUrl: string; price: number; productName: string }>('POST', `/api/admin/products/${encodeURIComponent(productId)}/trial-order`); }
  freeGame(productId: string) { return this.request<{ code: string; hostClaim: string; productName: string }>('POST', '/api/admin/free-game', { productId }); }
  disableGame(code: string) { return this.request<{ disabled: boolean; changed: boolean }>('POST', `/api/admin/games/${encodeURIComponent(code)}/disable`); }
  enableGame(code: string) { return this.request<{ disabled: boolean; changed: boolean }>('POST', `/api/admin/games/${encodeURIComponent(code)}/enable`); }
  reclaim(code: string) { return this.request<{ code: string; hostClaim?: string | null }>('POST', `/api/admin/games/${encodeURIComponent(code)}/host-claim`); }
  checkOrderPayment(id: string) { return this.request<{ result: string }>('POST', `/api/admin/orders/${id}/check-payment`); }
  /** How new orders are paid: 'provider' = SUMIT, 'contact' = a request to the site's inbox. */
  paymentMode() { return this.request<PaymentMode>('GET', '/api/admin/payment-mode'); }
  setPaymentMode(mode: PaymentMode['mode']) { return this.request<PaymentMode>('PUT', '/api/admin/payment-mode', { mode }); }
  markOrderPaid(id: string) { return this.request<{ result: string; gameCode?: string | null }>('POST', `/api/admin/orders/${id}/mark-paid`); }
  cancelOrder(id: string) { return this.request<{ result: string }>('POST', `/api/admin/orders/${id}/cancel`); }
  markOrderRefunded(id: string) { return this.request<{ result: string }>('POST', `/api/admin/orders/${id}/mark-refunded`); }
  csvUrl(f: AdminFilters) { return '/api/admin/orders.csv' + filterQuery(f); }
  games(f: AdminFilters) { return this.request<AdminGame[]>('GET', '/api/admin/games' + filterQuery(f)); }
  game(code: string) { return this.request<any>('GET', `/api/admin/games/${encodeURIComponent(code)}`); }
  products() { return this.request<AdminProduct[]>('GET', '/api/admin/products'); }
  updateProduct(id: string, body: object) { return this.request<AdminProduct>('PUT', `/api/admin/products/${encodeURIComponent(id)}`, body); }
  audit() { return this.request<AuditEntry[]>('GET', '/api/admin/audit'); }
  emailSetup() { return this.request<EmailSetup>('GET', '/api/admin/email/status'); }
  startGmail() { return this.request<{ url: string }>('POST', '/api/admin/email/google/start'); }
  testEmail() { return this.request<{ ok: boolean; message: string }>('POST', '/api/admin/email/test'); }
  mailing(f: MailingFilters) { return this.request<MailingList>('GET', '/api/admin/mailing' + mailingQuery(f)); }
  mailingCsvUrl(f: MailingFilters) { return '/api/admin/mailing.csv' + mailingQuery(f); }
  /** Active marketing consents only — the server decides who is in it. */
  audienceCsvUrl() { return '/api/admin/mailing/audience.csv'; }
  customer(email: string) { return this.request<CustomerDetails>('GET', '/api/admin/mailing/customer?' + new URLSearchParams({ email }).toString()); }
  referrals(f: ReferralFilters) { return this.request<ReferralList>('GET', '/api/admin/referrals' + mailingQuery(f)); }
  referralsCsvUrl(f: ReferralFilters) { return '/api/admin/referrals.csv' + mailingQuery(f); }
  statistics(from: string, to: string, bucket: string) {
    return this.request<Statistics>('GET', '/api/admin/statistics?' + new URLSearchParams({ from, to, bucket }).toString());
  }
  taste(from: string, to: string, bucket: string) {
    return this.request<TasteStats>('GET', '/api/admin/taste?' + new URLSearchParams({ from, to, bucket }).toString());
  }
  draw() { return this.request<DrawList>('GET', '/api/admin/draw'); }
  /** Marks the link's next earned gift as given; sequence = the gift's number as this screen saw it (given + 1). */
  giveGift(linkId: string, sequence: number, note: string) { return this.request<{ ok: boolean }>('POST', `/api/admin/draw/gifts/${linkId}/give`, { sequence, note }); }
  /** Takes back the last gift marked for the link (sequence = its number). */
  undoGift(linkId: string, sequence: number) { return this.request<{ ok: boolean }>('POST', `/api/admin/draw/gifts/${linkId}/undo`, { sequence }); }
  referral(id: string) { return this.request<ReferralDetails>('GET', `/api/admin/referrals/${id}`); }
  setReferralActive(id: string, active: boolean) { return this.request<void>('POST', `/api/admin/referrals/${id}/status`, { active }); }
  /** Every question of the home page, the ones the site shipped with included. */
  faq() { return this.request<{ custom: FaqRow[] }>('GET', '/api/admin/faq'); }
  addFaq(body: object) { return this.request<FaqRow>('POST', '/api/admin/faq', body); }
  updateFaq(id: string, body: object) { return this.request<FaqRow>('PUT', `/api/admin/faq/${id}`, body); }
  deleteFaq(id: string) { return this.request<void>('DELETE', `/api/admin/faq/${id}`); }
  coupons() { return this.request<CouponRow[]>('GET', '/api/admin/coupons'); }
  createCoupon(body: object) { return this.request<{ id: string; code: string }>('POST', '/api/admin/coupons', body); }
  updateCoupon(id: string, body: object) { return this.request<{ id: string; code: string }>('PUT', `/api/admin/coupons/${id}`, body); }
  setCouponActive(id: string, active: boolean) { return this.request<void>('POST', `/api/admin/coupons/${id}/status`, { active }); }
  couponOrders(id: string) { return this.request<CouponUse[]>('GET', `/api/admin/coupons/${id}/orders`); }
}
