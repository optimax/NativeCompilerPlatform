/* errno.h - a stand-in for the freestanding reference build of CORE-MATH (errno is not kept). */
#pragma once
static int errno;
#define EDOM 33
#define ERANGE 34
