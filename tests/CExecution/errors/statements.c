/* Statements and calls that are wrong. */
void nothing(void) { return 1; }
int something(void) { return; }
struct P { int x; } p;
int main(void)
{
    break;
    goto nowhere;
    switch (1) { case 1: case 1: ; default: ; default: ; }
    case 5: ;
    if (p) return 1;
    p.y = 2;
    p + 1;
    int *a = &p.x; char *b = a;
    5();
    something(1);
    int x = nothing();
    return *x;
}
