/* stdio.h - a stand-in for the freestanding reference build: CORE-MATH prints only when its correct rounding fails. */
#pragma once
#define printf(...) ((void)0)
#define fprintf(...) ((void)0)
