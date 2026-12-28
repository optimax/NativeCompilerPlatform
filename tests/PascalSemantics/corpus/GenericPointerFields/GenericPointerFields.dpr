program GenericPointerFields;

{$APPTYPE CONSOLE}

// A generic instance's field of a pointer to its type parameter (P: ^T of a TBox<Integer>), as dcc64 37.0 checks what is
// given it and what it is given to (TO-DO-PAS "Native Pascal: E2010 for a Value Given to a Generic Instance's Field of a
// Pointer to Its Type Parameter"): E2010 naming it '^T' for a value of another type and, under {$T-}, a declared pointer
// type of its target (PInteger, PT); an anonymous pointer to its target (Q: ^Integer, another generic's ^K) and @X taken,
// under {$T+} a declared one too, @X of another target E2010 ('Pointer'). dcc64's lines. Written for these checks.

type
  TBox<T> = record
    P: ^T;
    V: T;
    A: array[0..1] of ^T;
  end;

  TCls<T> = class
    P: ^T;
  end;

  TPair<K, V> = record
    PK: ^K;
    PV: ^V;
  end;

  PT = ^Integer;

procedure TakeValue(X: PInteger);
begin
end;

procedure TakeAnon(const X: Pointer);
begin
end;

var
  B1: TBox<Integer>;
  B2: TBox<string>;
  B3: TBox<TBox<Integer>>;
  C1: TCls<Integer>;
  P2: TPair<Integer, string>;
  I: Integer;
  S: string;
  PI: PInteger;
  Q: ^Integer;
  R: PT;
  PS: PString;
  D: Double;
begin
  B1.P := 5;
  B1.P := PI;
  B1.P := @I;
  B1.P := Q;
  B1.P := R;
  B1.P := nil;
  B1.P := @S;
  B1.P := PS;
  B1.P := @D;
  B1.P := B1.P;
  B2.P := @S;
  B2.P := PS;
  B2.P := @I;
  PI := B1.P;
  Q := B1.P;
  I := B1.P;
  B1.V := 'a';
  C1.P := 5;
  C1.P := PI;
  C1.P := @I;
  B1.A[0] := PI;
  B1.A[1] := 7;
  B3.P := @B1;
  B3.P := 5;
  B3.P^.P := PI;
  P2.PK := PI;
  P2.PV := 5;
  P2.PK := P2.PV;
  P2.PV := @S;
  TakeValue(B1.P);
  TakeAnon(B1.P);
  B1.P^ := 'a';
  I := B1.P^;
  {$T+}
  B1.P := PI;
  B1.P := R;
  PI := B1.P;
  B1.P := @I;
  B1.P := @S;
  B2.P := @I;
  B1.P := 5;
  {$T-}
  B1.P := PI;
  B1.P := B1.A[0];
  B1.P := C1.P;
  C1.P := B1.P;
  P2.PK := B1.P;
  B1.P := P2.PK;
  B1.P := B3.P^.P;
end.
