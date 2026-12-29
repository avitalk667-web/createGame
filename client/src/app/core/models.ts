// Shapes shared with the ASP.NET Core server (camelCase JSON).

export type Phase = 'lobby' | 'intro' | 'playing' | 'completed';
export type PuzzleStatus = 'locked' | 'active' | 'solved';

export interface Appearance {
  skin?: number;
  hair?: number;
  glasses?: number;
  bag?: number;
}

export interface PlayerDto {
  id: string;
  nickname: string;
  characterId: CharacterId;
  appearance: Appearance | null;
  seat: number;
  isReady: boolean;
  isConnected: boolean;
  isHost: boolean;
  /** connected · away (disconnected, the seat is reserved until seatHeldUntil) · released (seat given up; record kept) */
  seatStatus?: 'connected' | 'away' | 'released';
  seatHeldUntil?: string | null;
}

export interface PuzzleStateDto {
  id: string;
  status: PuzzleStatus;
  attempts: number;
  hintsRevealed: number;
  hints: string[];
  cooldownUntil?: string;
  solvedBy?: string;
  solvedAt?: string;
}

export interface GoldenLetter {
  letter: string;
  zone: string;
}

export interface Achievement {
  id: string;
  title: string;
  description: string;
}

export interface ResultDto {
  durationSeconds: number;
  playersCount: number;
  hintsUsed: number;
  wrongAttempts: number;
  puzzlesSolved: number;
  puzzlesTotal: number;
  achievements: Achievement[];
}

export interface RoomSnapshot {
  roomId: string;
  code: string;
  scenarioId: string;
  phase: Phase;
  round: number;
  hostPlayerId?: string;
  players: PlayerDto[];
  minPlayers: number;
  maxPlayers: number;
  startBlocker?: string;
  introStartedAt?: string;
  startedAt?: string;
  endedAt?: string;
  serverNow: string;
  introSeconds: number;
  unlockedZones: string[];
  puzzles: PuzzleStateDto[];
  inventory: string[];
  worldItems: string[];
  placedItems: string[];
  letters: GoldenLetter[];
  result?: ResultDto;
  /** Room the whole group belongs in — decided by the server. */
  activeZone: string;
  /** Shared state of mechanism puzzles (Hanukkah game), by puzzle id. */
  mechanisms?: Record<string, MechanismState> | null;
  /** Texts the admin changed for this game (fixed when it started), by puzzle — merged over its public data. Never answers. */
  questions?: Record<string, Record<string, unknown>> | null;
  /** Discovered clue id → player who found it first. */
  clues?: Record<string, string> | null;
  /** Personal and group score (only games with scoring). */
  score?: ScoreDto | null;
  /** A room that just opened and waits for the group's "Continue". */
  pendingZone?: string | null;
  pendingSince?: string | null;
  continueFallbackSeconds?: number;
  seatsTaken?: number;
  seatHoldMinutes?: number;
  /** When the server unlocked it; clients move the group at activeZoneSince + transitionDelayMs. */
  activeZoneSince?: string;
  transitionDelayMs: number;
}

export interface HubResult<T = any> {
  ok: boolean;
  code: string;
  message: string;
  data?: T;
  snapshot?: RoomSnapshot;
}

export interface GameNotice {
  kind: string;
  message: string;
  playerId?: string;
  puzzleId?: string;
  voiceLine?: string;
  itemId?: string;
  zone?: string;
  points?: number;
}

export interface MechanismState {
  slots: Record<string, string>;
  slotBy: Record<string, string>;
  ready: boolean;
  backs: Record<string, string>;
  key: number[];
  levers: boolean[];
  progress: number;
  rotations: number[];
  /** The scales: -1 the left pan is heavier, 0 level, 1 the right pan is heavier. */
  tilt?: number;
  revealed?: string | null;
  lit?: number[][];
  reached?: boolean;
  /** "Check the arrangement": for each checked place, whether its item is right (kept until the place changes). */
  verdict?: Record<string, boolean>;
  /** Maze: the player moving the key, and until when (the server's short hold). */
  controller?: string | null;
  controlUntil?: string | null;
  /** Inspection: objects examined, and those whose hidden symbol was uncovered. */
  found?: string[];
  symbols?: string[];
  /** Goes up with every change the server accepts; who made the last one (a change based on an older version is refused). */
  rev?: number;
  /** The free game's pendulum: when the round's swing started (server time), whether it swings, misses, where it stopped. */
  startedAt?: string | null;
  running?: boolean;
  misses?: number;
  frozenAngle?: number | null;
  /** The free game's rune chain: the stage as everyone may see it ('?' = a light in the dark) and the symbols pressed. */
  shown?: string[] | null;
  input?: string[] | null;
  lastBy?: string | null;
  lastById?: string | null;
}

export interface PlayerScore {
  playerId: string;
  nickname: string;
  points: number;
  solved: number;
  contributions: number;
  rank: number;
}

export interface TitleDto {
  id: string;
  title: string;
  description: string;
  icon: string;
  count: number;
  winners: string[];
}

export interface ScoreDto {
  group: number;
  rooms: Record<string, number>;
  hintsByZone: Record<string, number>;
  hintsUsed: number;
  players: PlayerScore[];
  tie: boolean;
  /** The personal titles, sent once the game has ended (several winners on a tie, none when nobody earned it). */
  titles?: TitleDto[] | null;
}

export interface ClueContent {
  id: string;
  zone: string;
  title: string;
  text: string;
}

export interface ChatMessage {
  id: string;
  playerId: string;
  nickname: string;
  text?: string;
  emote?: string;
  at: string;
}

export interface RemotePosition {
  x: number;
  y: number;
  z: number;
  ry: number;
  zone: string;
}

// ---- scenario content (public, no solutions) ----

export interface ZoneContent {
  id: string;
  name: string;
  order: number;
  icon: string;
  entryLine: string;
  /** Short story shown when the group enters the room. */
  story?: string | null;
}

export interface ItemContent {
  id: string;
  name: string;
  description: string;
  zone: string;
  spawnedAtStart: boolean;
}

export interface PuzzleContent {
  id: string;
  order: number;
  type: 'cipher' | 'sequence' | 'sound' | 'split' | 'items' | 'final' | 'slots' | 'maze' | 'mosaic' | 'compass' | 'pipes' | 'assembly' | 'bridge' | 'build';
  zone: string;
  title: string;
  objective: string;
  instructions: string;
  publicData: any;
  success: string;
  failure: string;
  rewardLetter?: string;
  rewardItem?: string;
  unlocksZone?: string;
  requiresPuzzle?: string;
  /** Number of official hints (their texts come from the server one by one). */
  hintCount?: number;
  /** An extra puzzle: personal points only — it never blocks a door or the end of the game. */
  bonus?: boolean;
}

export interface ScenarioContent {
  id: string;
  name: string;
  tagline: string;
  description: string;
  durationMinutes: string;
  difficulty: string;
  minPlayers: number;
  maxPlayers: number;
  zones: ZoneContent[];
  items: ItemContent[];
  recipes: { inputs: string[]; output: string; message: string }[];
  puzzles: PuzzleContent[];
  achievements: Achievement[];
  clues?: ClueContent[];
  zoneDifficulty?: Record<string, string>;
  /** noHint: the group bonus for a puzzle solved without a hint (none in the rooms listed in noHintSkipZones). */
  scoring?: { room: Record<string, number>; hintPenalty: number; noHint?: number; noHintSkipZones?: string[] } | null;
}

export interface ScenarioSummary {
  id: string;
  name: string;
  tagline: string;
  description: string;
  durationMinutes: string;
  difficulty: string;
  minPlayers: number;
  maxPlayers: number;
}

export type CharacterId = 'explorer' | 'scholar' | 'navigator' | 'detective';

export interface CharacterInfo {
  id: CharacterId;
  name: string;
  tagline: string;
  image: string;
  icon: string;
  defaults: Required<Appearance>;
}

/** Character roster from the visual addendum: boys only, kippah, white shirt, black trousers. */
export const CHARACTERS: CharacterInfo[] = [
  { id: 'explorer', name: 'החוקר', tagline: 'מגלה רמזים חבויים', image: 'img/char-explorer.jpg', icon: 'compass', defaults: { skin: 0, hair: 0, glasses: 0, bag: 0 } },
  { id: 'scholar', name: 'המלומד', tagline: 'מפענח כתבי סתרים', image: 'img/char-scholar.jpg', icon: 'book', defaults: { skin: 1, hair: 1, glasses: 1, bag: 1 } },
  { id: 'navigator', name: 'הנווט', tagline: 'מוצא את הדרך הנכונה', image: 'img/char-navigator.jpg', icon: 'map', defaults: { skin: 2, hair: 0, glasses: 0, bag: 2 } },
  { id: 'detective', name: 'הבלש', tagline: 'שם לב לפרטים הקטנים', image: 'img/char-detective.jpg', icon: 'magnifier', defaults: { skin: 0, hair: 2, glasses: 1, bag: 3 } },
];

export const characterInfo = (id: string | undefined) => CHARACTERS.find((c) => c.id === id) ?? CHARACTERS[0];

/** A purchasable game from the shared catalog (/api/products). The price always comes from the server. */
export interface Product {
  id: string;
  name: string;
  tagline: string;
  description: string;
  price?: number | null;
  /** Optional "was" price shown struck through next to `price`. Display only: the charge is always `price`. */
  previousPrice?: number | null;
  currency: string;
  coverImage: string;
  gallery: { src: string; caption: string }[];
  features: string[];
  included: string[];
  minPlayers: number;
  maxPlayers: number;
  /** Approximate play time from the server; null/missing = not set, nothing is shown. */
  duration?: { minutes: number; atLeast: boolean } | null;
  scenarioId?: string | null;
  playable: boolean;
  priceSet: boolean;
  /** Published, priced, playable and a payment provider is active. */
  purchasable: boolean;
  paymentsAvailable: boolean;
  /** The payment is arranged by contact (the admin's switch), not on a payment page. */
  contactPayment?: boolean;
  /** The active provider is a sandbox: no real charge. */
  testPayments: boolean;
  /** A free trial game: started without payment (spec 1). */
  isFree?: boolean;
  /** Purchase availability set by the admin: open, scheduled to open later (Israel time) or paused. */
  saleState?: 'open' | 'scheduled' | 'paused';
  saleOpensAt?: string | null;
  /** "13.12.2026 בשעה 20:00" (Israel time). */
  saleOpensLabel?: string | null;
}

export interface FaqEntryView { id: string; question: string; answer: string }

/** The price the server will charge with a coupon (computed on the server, shown before paying). */
export interface CouponQuote { code: string; kind: 'percent' | 'fixed'; value: number; originalPrice: number; discount: number; finalPrice: number; currency: string }

export type OrderStatus = 'pending' | 'paid' | 'failed' | 'cancelled' | 'refunded';

export interface OrderView {
  id: string;
  number: number;
  productId: string;
  productName: string;
  provider: string;
  price: number;
  /** Before a coupon (null on old orders), the discount and the code that was used. */
  originalPrice?: number | null;
  discount?: number;
  couponCode?: string | null;
  currency: string;
  status: OrderStatus;
  isTest: boolean;
  createdAt: string;
  paidAt?: string;
  emailOnFile: boolean;
  maxPlayers: number;
  game?: { code: string; phase: string; playerCount: number } | null;
  canOpenGame: boolean;
  gameBlockedReason?: string | null;
  /** The payment came after the coupon's limit was reached: refunded by hand, no game. */
  paymentNeedsRefund?: boolean;
}

/** The treasure chest of a paid order ("תיבת האוצר"). The draw is the server's; the prize is sent only once the chest is opened. */
export interface TreasureView {
  /** "none": this order has no chest. "drawn": its one draw is stored on the server. */
  state: 'none' | 'drawn';
  hasPrize?: boolean;
  revealed?: boolean;
  surprise?: string;
  animation?: 'chest' | 'glow' | 'simple';
  /** A coupon is bound to an email address before its code is shown. */
  needsEmail?: boolean;
  /** The server confirmed the prize's email was sent. */
  emailSent?: boolean;
  prize?: TreasurePrizeView | null;
}

export interface TreasurePrizeView {
  key: string;
  kind: 'none' | 'percent' | 'gift';
  name: string;
  title: string;
  message: string;
  revoked: boolean;
  /** code is null once the coupon was emailed: the buyer types it from that email at checkout. */
  coupon?: { code: string | null; percent: number; expiresAt: string; expiresAtText: string; status: 'active' | 'redeemed' | 'expired' | 'cancelled'; email?: string | null } | null;
  gift?: {
    productId: string; name: string; tagline: string; description: string; coverImage: string; minPlayers: number; maxPlayers: number;
    status: 'ready' | 'opened' | 'played' | 'revoked'; canOpen: boolean; gameCode?: string | null;
  } | null;
}

export function formatAmount(amount: number, currency: string): string {
  const n = Number.isInteger(amount) ? String(amount) : amount.toFixed(2);
  return currency === 'ILS' ? `${n} ₪` : `${n} ${currency}`;
}

export function formatPrice(p: Product): string | null {
  if (p.isFree) return 'חינם';
  if (p.price == null) return null;
  return formatAmount(p.price, p.currency);
}

/** The struck-through "was" price, only when it is above a set current price of a paid game; otherwise null. */
export function formatPreviousPrice(p: Product): string | null {
  if (p.isFree || p.price == null || p.previousPrice == null || !(p.previousPrice > p.price)) return null;
  return formatAmount(p.previousPrice, p.currency);
}

/** "כ־60 דקות" / "כ־60 דקות ומעלה", or null when the game has no play time set. */
export function durationLabel(p: Pick<Product, 'duration'>): string | null {
  const d = p.duration;
  if (!d || !(d.minutes > 0)) return null;
  return `כ־${d.minutes} דקות${d.atLeast ? ' ומעלה' : ''}`;
}

export function playersLabel(p: Product): string {
  return p.minPlayers > 1 ? `${p.minPlayers}–${p.maxPlayers} משתתפים` : `1–${p.maxPlayers} משתתפים`;
}

/** "הצופן הזוגי": a personal letter as its envelope (no text). */
export interface LetterEnvelope {
  id: string;
  from: string;
  createdAt: string;
  openedAt: string | null;
  round: number;
}

export interface LetterView extends LetterEnvelope {
  text: string;
}

/** What this player may read: letters sent to them, the status of the one they sent, and a solo letter they kept. */
export interface LettersView {
  inbox: LetterView[];
  sent: { id: string; hasRecipient: boolean; createdAt: string; deliveredAt: string | null; openedAt: string | null } | null;
  kept: LetterView | null;
  solo: boolean;
}
