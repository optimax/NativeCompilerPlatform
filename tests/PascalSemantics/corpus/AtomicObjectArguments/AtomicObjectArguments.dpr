program AtomicObjectArguments;
{ AtomicExchange and AtomicCmpExchange of objects, class references and interfaces, as dcc64 37.0 reports them (TO-DO-PAS
  "Native Pascal: E2008 for AtomicExchange and AtomicCmpExchange of an Object, as dcc64"): such a target E2008 at the token
  after it, a field's and an element's too, its call's value then assigned or written without more errors; a value that
  is an object, a class reference, a class's name or an interface E2008 at the token after it, whatever the target; nil
  given a target refused taken, as AtomicCmpExchange's fourth argument; a Boolean given one E2008; an object exchanged
  through a pointer (PPointer(@O)^, Pointer(O)) taken. Each argument on a line of its own where both are refused, so that
  dcc64's rule for errors close together leaves none out. Written for these checks; the lines are dcc64 37.0's. }
{$APPTYPE CONSOLE}

type
  TC = class
  end;

  TD = class(TC)
  end;

  TR = record
    F: TObject;
  end;

procedure Targets;
var
  O, O2: TObject;
  C: TC;
  D: TD;
  K: TClass;
  I: IInterface;
  R: TR;
  A: array[0..1] of TObject;
  B: Boolean;
begin
  AtomicExchange(O, nil);
  AtomicExchange(O,
    O2);
  AtomicExchange(C,
    D);
  AtomicCmpExchange(O,
    nil,
    O2);
  AtomicCmpExchange(O,
    O2,
    nil,
    B);
  AtomicExchange(K, nil);
  AtomicExchange(K,
    TObject);
  AtomicExchange(I, nil);
  AtomicExchange(R.F, nil);
  AtomicExchange(A[1], nil);
  AtomicExchange(B,
    True);
end;

procedure Values;
var
  O: TObject;
  P: Pointer;
  N: NativeInt;
  K: TClass;
  I: IInterface;
begin
  AtomicExchange(P, O);
  AtomicExchange(N, O);
  AtomicCmpExchange(P,
    O,
    nil);
  AtomicExchange(P, K);
  AtomicExchange(P, I);
  AtomicExchange(P, TObject);
end;

procedure Results;
var
  O: TObject;
  P: Pointer;
  N: NativeInt;
  S: string;
begin
  P := AtomicExchange(O, nil);
  O := AtomicExchange(O, nil);
  N := AtomicExchange(O, nil);
  S := AtomicExchange(O, nil);
  WriteLn(AtomicExchange(O, nil));
  N := AtomicExchange(O, nil) + 1;
end;

procedure Taken;
var
  O, O2: TObject;
  P: Pointer;
begin
  O := nil;
  O2 := nil;
  P := AtomicExchange(PPointer(@O)^, Pointer(O2));
  P := AtomicCmpExchange(PPointer(@O)^, nil, Pointer(O2));
  P := AtomicExchange(P, Pointer(O));
  WriteLn(P = nil, O = nil);
end;

begin
  Targets;
  Values;
  Results;
  Taken;
end.
