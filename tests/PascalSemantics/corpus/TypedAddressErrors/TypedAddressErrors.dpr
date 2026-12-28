program TypedAddressErrors;

(* @X under {$T+} ({$TYPEDADDRESS ON}), a pointer to X's type, given where that type does not go, as dcc64 37.0 reports
  it (TO-DO-PAS "Native Pascal: {$T+} and the Type of @X", its probes): E2010 naming the target's type and 'Pointer', as
  dcc64 names any pointer of no name, for a variable's, a field's, an element's, a parameter's, Self's, a typed
  constant's, a property's that reads a field and a string's character given to another typed pointer, an integer, an
  argument, a typed constant or an initialized variable; a routine's address, a procedural variable's code (@F) and its
  address (@@F) given to a procedural type E2010 too, and to another pointer of no name E2008, as two pointers named
  'Pointer' both (a ^Word given a ^Double too, under either switch); @F given to a var parameter of Pointer E2033. An
  untyped parameter's address and Addr(X) are Pointer still, and under {$T-} every @X is, which each pointer takes. The
  switch is read where the reading of @X has got to, the token after it. Written for these checks. *)

{$APPTYPE CONSOLE}

type
  TRec = record F: Integer; D: Double; end;
  TObj = object F: Integer; end;
  TProc = procedure;
  TProcI = procedure(I: Integer);
  TEvent = procedure of object;
  TFoo = class
    FField: Integer;
    FTag: Integer;
    procedure M;
    procedure N;
    property Tag: Integer read FTag;
  end;

var
  I, J: Integer;
  B: Byte;
  R: TRec;
  A: array[1..3] of Integer;
  O: TObj;
  Foo: TFoo;
  S: string;
  P: Pointer;
  PB: PByte;
  PI: PInteger;
  PW: ^Word;
  PQ: ^Double;
  PAC: PAnsiChar;
  PP: TProc;
  PPP: ^TProc;
  PPI: TProcI;
  E: TEvent;
  PE: ^TEvent;

procedure TFoo.M;
begin
end;

procedure Proc;
begin
end;

procedure Ov; overload;
begin
end;

procedure Ov(I: Integer); overload;
begin
end;

function Func: Integer;
begin
  Result := 1;
end;

procedure TakeB(P: PByte);
begin
end;

procedure TakeP(P: TProc);
begin
end;

procedure TakeVar(var X: Pointer);
begin
end;

{$T+}

const
  TC: Integer = 5;
  CP: PByte = @I;
  CQ: PInteger = @I;

var
  V: PByte = @I;
  V2: PInteger = @I;

procedure TFoo.N;
begin
  PB := @FField;
  PB := @Self;
  PB := @Self.FField;
  PI := @FField;
end;

procedure Params(var X: Integer; const Y: Integer; Z: Integer; var U; out W: Integer);
begin
  PB := @X;
  PB := @Y;
  PB := @Z;
  PB := @U;
  PB := @W;
  PI := @X;
end;

procedure Typed;
begin
  PB := @I;
  PB := @R;
  PB := @R.F;
  PI := @R.F;
  PI := @R.D;
  PB := @A[1];
  PI := @A[1];
  PB := @O.F;
  PB := @Foo;
  PB := @Foo.FField;
  PB := @S;
  PAC := @S[1];
  PB := @PI;
  PB := @PI^;
  PB := @TC;
  PB := @Foo.Tag;
  PB := Addr(I);
  P := @I;
  J := @I;
  J := @Proc;
  TakeB(@I);
  TakeB(@B);
  TakeP(@Proc);
  PP := @Proc;
  PP := @Ov;
  PPI := @Ov;
  PP := @PP;
  PP := @@PP;
  PP := Addr(Proc);
  P := @Proc;
  P := @PP;
  P := @E;
  PW := @Proc;
  PW := @Func;
  PW := @Ov;
  PW := @TFoo.M;
  PW := @PP;
  PW := @@PP;
  PW := @E;
  PW := @R.D;
  PB := @Proc;
  PPP := @Proc;
  PPP := @PP;
  PPP := @@PP;
  PE := @E;
  PE := @@E;
  @PP := P;
  @PP := @Proc;
  @PP := PB;
  TakeVar(@PP);
  PB := PByte(@PP);
  PW := PQ;
  PB := {$T-} @I; {$T+}
  PB := @I {$T-}; {$T+}
  PB := @I;
end;

{$T-}

procedure Untyped;
begin
  PB := @I;
  PB := @R.D;
  PI := @R.D;
  PW := @I;
  PP := @Proc;
  PP := @PP;
  PW := @Proc;
  PPP := @Proc;
  @PP := @Proc;
  PW := PQ;
  PB := {$T+} @I; {$T-}
  {$T+}
  PB := @I {$T-};
  PB := @I;
end;

begin
end.
