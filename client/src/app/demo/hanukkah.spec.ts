import { couponPrice } from './hanukkah-campaign.component';
import { countdownParts } from './hanukkah-countdown.component';

describe('Hanukkah campaign', () => {
  it('prices a percent coupon the way the server does (agorot, half away from zero, never below the minimum charge)', () => {
    expect(couponPrice(99, 10)).toBe(89.1);
    expect(couponPrice(149, 10)).toBe(134.1);
    expect(couponPrice(100, 10)).toBe(90);
    expect(couponPrice(0.05 * 21, 10)).toBe(1); // 1.05 − 0.105 → the minimum charge of 1
    expect(couponPrice(1.25, 10)).toBe(1.12); // 0.125 rounds up to 0.13
  });

  it('splits the time left and never counts below zero', () => {
    expect(countdownParts(((3 * 24 + 4) * 3600 + 5 * 60 + 6) * 1000 + 400)).toEqual({ days: 3, hours: 4, minutes: 5, seconds: 6 });
    expect(countdownParts(999)).toEqual({ days: 0, hours: 0, minutes: 0, seconds: 0 });
    expect(countdownParts(0)).toBeNull();
    expect(countdownParts(-5000)).toBeNull();
    expect(countdownParts(NaN)).toBeNull();
  });
});
