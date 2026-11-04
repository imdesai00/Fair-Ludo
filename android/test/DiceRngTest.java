import com.offlineludo.DiceRng;

/** Statistical check of the exact generator the app uses: 1,000,000 six-sided and 500,000 five-sided draws. */
public class DiceRngTest {
    static double chi(long[] c, long n) { double e = (double) n / c.length, s = 0; for (long x : c) s += (x - e) * (x - e) / e; return s; }

    public static void main(String[] a) {
        long[] six = new long[6]; long sixAfterSix = 0, afterSix = 0; int prev = 0;
        for (int i = 0; i < 1_000_000; i++) { int v = DiceRng.nextInt(6); six[v]++; if (prev == 5) { afterSix++; if (v == 5) sixAfterSix++; } prev = v; }
        long[] five = new long[5];
        for (int i = 0; i < 500_000; i++) five[DiceRng.nextInt(5)]++;
        double c6 = chi(six, 1_000_000), c5 = chi(five, 500_000), r = (double) sixAfterSix / afterSix;
        System.out.printf("six-sided chi-square %.2f (5 d.f., fail above 20.52)%n", c6);
        System.out.printf("five-sided chi-square %.2f (4 d.f., fail above 18.47)%n", c5);
        System.out.printf("P(6 after 6) = %.4f (expect 0.1667)%n", r);
        boolean ok = c6 < 20.515 && c5 < 18.467 && Math.abs(r - 1.0 / 6) < 0.006 && DiceRng.nextInt(1) == -1 && DiceRng.nextInt(7) == -1 && DiceRng.nextInt(0) == -1;
        for (long x : six) ok &= Math.abs(x / 1e6 - 1.0 / 6) < 0.005;
        System.out.println(ok ? "DICE RNG OK" : "DICE RNG FAILED");
        System.exit(ok ? 0 : 1);
    }
}
