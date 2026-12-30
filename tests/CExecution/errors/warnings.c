/* What is only warned of. */
int main(void)
{
    const char *text = "a";
    char *dropped = text;
    unsigned char *sign = dropped;
    return *sign == *dropped ? 0 : 1;
}
