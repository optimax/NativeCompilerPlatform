# Writes programs\mathematics.h, the answers mathematics.c checks math.h by: computed to 80 digits, then rounded once.
#   python tests/CExecution/mathematics.py tests/CExecution/programs/mathematics.h
from decimal import *; from fractions import Fraction as Fr
import struct,random,math
getcontext().prec=90; getcontext().Emax=10**8; getcontext().Emin=-10**8
D=Decimal
def atan_s(x):   # |x| small
    s=t=x; n=1; x2=x*x
    while abs(t)>abs(s)*D(10)**-88: t=-t*x2; n+=2; s+=t/n
    return s
def atan(x):
    k=0
    while abs(x)>D('0.05'): x=x/(1+(1+x*x).sqrt()); k+=1
    return atan_s(x)*2**k if x else x
PI=4*atan(D(1))
def sincos(x):
    getcontext().prec=90+max(0,x.adjusted())+5 if x else 90
    q=(x/(PI/2)).to_integral_value(); 
    r=x-q*PI/2; 
    s=t=r; n=1
    while t and abs(t)>D(10)**-95: t=-t*r*r/((n+1)*(n+2)); n+=2; s+=t
    c=t=D(1); n=0
    while t and abs(t)>D(10)**-95: t=-t*r*r/((n+1)*(n+2)); n+=2; c+=t
    getcontext().prec=90
    m=int(q)%4
    return [(s,c),(c,-s),(-s,-c),(-c,s)][m]
def erf(x):
    s=t=x; n=0
    while abs(t)>abs(s)*D(10)**-88: n+=1; t=t*2*x*x/(2*n+1); s+=t
    return 2/PI.sqrt()*(-x*x).exp()*s
def erfc(x):
    if x<5:
        return 1-erf(x)
    b=x
    for n in range(4000,0,-1): b=x+D(n)/2/b
    return (-x*x).exp()/b/PI.sqrt()
B=[Fr(1)]
for m in range(1,61):
    B.append(-sum(Fr(math.comb(m+1,k))*B[k] for k in range(m))/(m+1))
def lg(x):   # x>0
    p=D(1)
    while x<60: p*=x; x+=1
    s=(x-D('0.5'))*x.ln()-x+(2*PI).ln()/2
    for k in range(1,30): b=B[2*k]; s+=D(b.numerator)/D(b.denominator)/(2*k*(2*k-1))/x**(2*k-1)
    return s-p.ln()
def gamma(x):
    if x>0: return lg(x).exp()
    return PI/(sincos(PI*x)[0]*lg(1-x).exp())
def lgam(x): return lg(x) if x>0 else (PI/abs(sincos(PI*x)[0])).ln()-lg(1-x)
def rnd(v,bits,emin,emax):   # nearest, half even -> float
    f=Fr(v); s=-1 if f<0 else 1; f=abs(f)
    if not f: return 0.0
    e=f.numerator.bit_length()-f.denominator.bit_length()
    if f<Fr(2)**e: e-=1
    e=max(e,emin); u=Fr(2)**(e-bits+1); k=f/u; n=k.numerator//k.denominator; r=k-n
    if r>Fr(1,2) or r==Fr(1,2) and n&1: n+=1
    if n*u>=Fr(2)**(emax+1): return s*math.inf
    return s*math.ldexp(n,e-bits+1)
d=lambda v:rnd(v,53,-1022,1023); f=lambda v:rnd(v,24,-126,127)
E1=lambda x:x.exp()
R={'sin':lambda x:sincos(x)[0],'cos':lambda x:sincos(x)[1],'tan':lambda x:(lambda s:s[0]/s[1])(sincos(x)),'exp':E1,'log':lambda x:x.ln(),'log2':lambda x:x.ln()/D(2).ln(),'log10':lambda x:x.log10(),
'atan':atan,'asin':lambda x:atan(x/(1-x*x).sqrt()),'acos':lambda x:PI/2-atan(x/(1-x*x).sqrt()),'sinh':lambda x:(E1(x)-E1(-x))/2,'cosh':lambda x:(E1(x)+E1(-x))/2,'tanh':lambda x:(E1(x)-E1(-x))/(E1(x)+E1(-x)),
'asinh':lambda x:(x+(x*x+1).sqrt()).ln(),'acosh':lambda x:(x+(x*x-1).sqrt()).ln(),'atanh':lambda x:((1+x)/(1-x)).ln()/2,'cbrt':lambda x:(1 if x>0 else -1)*(abs(x).ln()/3).exp()}
O={'expm1':lambda x:E1(x)-1,'log1p':lambda x:(1+x).ln(),'exp2':lambda x:(x*D(2).ln()).exp(),'erf':erf,'erfc':erfc,'tgamma':gamma,'lgamma':lgam,'sqrt':lambda x:x.sqrt()}
random.seed(712)
U=random.uniform; LU=lambda a,b:math.exp(U(math.log(a),math.log(b)))
dom={'sin':[1e5,0.5,3.0,1e-9],'cos':[1e5,1.57,3.0],'tan':[1e5,1.57,0.3],'exp':[700.5,-700.25,1e-5],'log':[1e300,0.999,1e-300],'log2':[3.0,1e-310],'log10':[1000.5,7.0],'asin':[0.5,-0.9999],'acos':[0.5,-0.3],'atanh':[0.5,-0.9999],'acosh':[1.0000001,1e200]}
def pts(n,fn):
    l=list(dom.get(fn,[]))
    for _ in range(n):
        l.append({'asin':lambda:U(-1,1),'acos':lambda:U(-1,1),'atanh':lambda:U(-1,1),'acosh':lambda:1+LU(1e-3,1e6),'log':lambda:LU(1e-200,1e200),'log2':lambda:LU(1e-5,1e5),'log10':lambda:LU(1e-5,1e5)}.get(fn,lambda:random.choice([-1,1])*LU(1e-4,60))())
    return l
rows=[];frows=[];hx=lambda v:v.hex() if v==v and abs(v)!=math.inf else ('INFINITY' if v>0 else '-INFINITY')
for n,fn in R.items():
    for x in pts(8,n): rows.append((n,x,d(fn(D(x))),0))
    for x in pts(5,n):
        x=f(D(x)); 
        if abs(x)<87 and x and (n not in('asin','acos','atanh') or abs(x)<1) and (n!='acosh' or x>1): frows.append((n+'f',x,f(fn(D(x)))))
own={'expm1':[1e-10,-1e-10,0.3,-0.3,1.0,-40.0,30.0,700.0]+[U(-2,2) for _ in range(20)],'log1p':[1e-10,-1e-10,-0.5,0.4,5.0,1e10,-0.999]+[U(-0.9,2) for _ in range(20)],'exp2':[0.5,-0.5,10.25,-1070.5,1023.9],
'erf':[1e-8,0.5,-0.5,1.0,1.49,1.51,2.0,3.0,5.5]+[U(0,4) for _ in range(25)],'erfc':[0.1,-0.5,0.89,0.91,1.4,1.6,2.9,3.1,10.0,26.0,27.0]+[U(0,20) for _ in range(30)],
'tgamma':[0.5,1.5,5.0,23.0,24.0,0.1,-0.5,-1.5,-10.3,12.9,13.1,50.5,100.25,170.6,171.5,-100.7,-170.2,1e-20]+[U(0.5,170) for _ in range(20)]+[U(-20,0) for _ in range(10)],
'lgamma':[0.5,1.0000001,0.9,1.49,1.51,1.9999999,2.0000001,2.59,2.61,3.0,19.9,20.1,1e3,1e10,1e300,-0.5,-10.3,0.6,0.69,0.71]+[U(0.5,30) for _ in range(25)],'sqrt':[2.0,1e-310,1e300,0.1]}
orow=[(n,x,d(O[n](D(x)))) for n,l in own.items() for x in l]
two=[('pow',2.5,3.7),('pow',0.1,-100.5),('pow',1.0000001,1e8),('pow',3.0,-20.0),('atan2',1.0,-2.0),('atan2',-3.0,0.5),('hypot',3.0,4.0),('hypot',1e200,1e200),('hypot',1e-200,2e-200),('hypot',1.5,1e-9)]+[('pow',LU(.01,100),U(-50,50)) for _ in range(8)]+[('hypot',LU(1e-3,1e3),LU(1e-3,1e3)) for _ in range(20)]
def ref2(n,x,y):
    x,y=D(x),D(y)
    if n=='pow': return (y*x.ln()).exp()
    if n=='hypot': return (x*x+y*y).sqrt()
    a=atan(y/x) if 0 else atan(x/y); return a if y>0 else a+(PI if x>=0 else -PI)
trow=[(n,x,y,d(ref2(n,x,y))) for n,x,y in two]
if __name__=='__main__':
    print(len(rows),len(frows),len(orow),len(trow))
    out=['/* Generated answers to math.c\'s checks: written by tests/CExecution/mathematics.py. */','static const struct { const char *name; double (*function)(double); double x, answer; } exact[] = {']
    out+=['    { "%s", %s, %s, %s },'%(n,n,hx(x),hx(a)) for n,x,a,_ in rows]+['};','static const struct { const char *name; float (*function)(float); float x, answer; } exact_float[] = {']
    out+=['    { "%s", %s, %sf, %s },'%(n,n,hx(x),hx(a)+('f' if 'x' in hx(a) else '')) for n,x,a in frows]+['};','static const struct { const char *name; double (*function)(double); double x, answer; } near[] = {']
    out+=['    { "%s", %s, %s, %s },'%(n,n,hx(x),hx(a)) for n,x,a in orow]+['};','static const struct { const char *name; double (*function)(double, double); double x, y, answer; } pairs[] = {']
    out+=['    { "%s", %s, %s, %s, %s },'%(n,n,hx(x),hx(y),hx(a)) for n,x,y,a in trow]+['};','']
    import sys; open(sys.argv[1],'w',newline='\n').write('\n'.join(out))
