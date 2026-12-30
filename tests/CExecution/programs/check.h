/* A program's checks: main returns the line of the first that fails, or 0. */
#define CHECK(...) do { if (!(__VA_ARGS__)) return __LINE__; } while (0)
