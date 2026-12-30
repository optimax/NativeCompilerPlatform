extern int missing(void);
int main(void)
{
    int x = "text";
    undeclared = 1;
    int *p = 5;
    const int c = 1;
    c = 2;
    5 = c;
    return missing(1);
}
