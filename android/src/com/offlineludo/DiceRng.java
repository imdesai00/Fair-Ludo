package com.offlineludo;

import java.security.SecureRandom;

/**
 * The dice. A die roll is exactly SecureRandom.nextInt(faces) + 1, with nothing in between: no weighting, no memory, no
 * knowledge of the board. (SecureRandom.nextInt(bound) itself rejects biased values, so every face is equally likely.)
 */
public final class DiceRng {
    private static final SecureRandom RNG = new SecureRandom();

    private DiceRng() {}

    /** Uniform integer in [0, bound) for bound 2..6, or -1 for any other request. */
    public static int nextInt(int bound) {
        if (bound < 2 || bound > 6) return -1;
        return RNG.nextInt(bound);
    }
}
