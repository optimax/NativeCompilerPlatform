/* stdlib.h - a stand-in for the freestanding reference build: exit (on a failure of correct rounding) traps. */
#pragma once
static inline void exit(int status) { (void)status; __builtin_trap(); }
