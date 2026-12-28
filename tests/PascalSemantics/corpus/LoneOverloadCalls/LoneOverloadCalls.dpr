program LoneOverloadCalls;

{ A routine declared overload that is the only one of its name in scope is checked as overloads are (TO-DO-PAS "Native
  Pascal: E2250 for a Lone Routine Declared overload"), as dcc64 37.0 checks it: a call its parameters do not take is
  E2250, too few arguments too, each argument beyond its parameters E2034 before it; a procedural value of another
  signature E2009; its name where its call's value is wanted (I := H, WriteLn(H), H + 1, case H of, Integer(H), I := P
  of a procedure) E2250, as of two overloads none of which is called without arguments, where a routine that is not
  overloaded is E2035. A method's (bare in its class's method too), an override's of an overloaded method, a used
  unit's, a nested routine's alike; an object given to its parameter of a reference to type the class implements E2250,
  a method reference's value given to its IInterface parameter E2010. A routine's name given to overloads, or to one
  alone, that take neither it nor its call is its call's own error (E2250 of overloads, E2035 of a routine that is not
  overloaded), and decides nothing more. Correct calls of one report nothing but W1012 of a constant beyond its range. }

{$APPTYPE CONSOLE}

uses
  LoneOverloadCallsUnit;

type
  TPI = procedure(N: Integer);
  TPS = procedure(const S: string);
  TRI = reference to procedure;
  TFR = reference to function: Integer;

  TImpl = class(TInterfacedObject, TRI)
    procedure Invoke;
  end;

  TFoo = class
    procedure M(N: Integer); overload;
    function G(N: Integer): Integer; overload;
    procedure Work;
  end;

  TBase = class
    procedure V(N: Integer); overload; virtual;
  end;

  TDesc = class(TBase)
    procedure V(N: Integer); override;
  end;

procedure X(N: Integer); overload; begin end;
function F(N: Integer): Integer; overload; begin Result := N end;
procedure V(var N: Integer); overload; begin end;
procedure D(N: Integer; const S: string = ''); overload; begin end;
procedure Two(A, B: Integer); overload; begin end;
procedure XB(B: Byte); overload; begin end;
function H(N: Integer): Integer; overload; begin Result := N end;
function H2(N: Integer): Integer; overload; begin Result := N end;
function H2(const S: string): Integer; overload; begin Result := 0 end;
function H3(N: Integer): Integer; begin Result := N end;
procedure P1(N: Integer); overload; begin end;
procedure M(const S: string); overload; begin end;
procedure TakeI(I: Integer); begin end;
procedure TakeO(N: Integer); overload; begin end;
procedure TakeO(const S: string); overload; begin end;
procedure TakeL(N: Integer); overload; begin end;
procedure PairO(A, B: Integer); overload; begin end;
procedure TakeR(R: TRI); overload; begin end;
procedure TakeIntf(const I: IInterface); overload; begin end;

procedure TImpl.Invoke; begin end;
procedure TFoo.M(N: Integer); begin end;
function TFoo.G(N: Integer): Integer; begin Result := N end;
procedure TBase.V(N: Integer); begin end;
procedure TDesc.V(N: Integer); begin end;

procedure TFoo.Work;
begin
  M(1);
  M('a');
end;

procedure Correct;
var
  I: Integer;
  PI: TPI;
begin
  X(1);
  I := F(2);
  V(I);
  D(1);
  D(1, 'a');
  Two(1, 2);
  PI := X;
  PI(I);
  XB(300);
  I := H(3) + F(I);
  WriteLn(I);
end;

procedure Calls;
var
  I: Integer;
  PS: TPS;
begin
  X('a');
  X;
  I := F('a');
  V(5);
  D(1, 2);
  Two(1);
  Two('a', 'b');
  PS := X;
  X(1,
    2
    );
  Two('a',
    2,
    3
    );
  Y('a');
  WriteLn(I);
end;

procedure Names;
var
  I: Integer;
begin
  I := H;
  WriteLn(H);
  TakeI(H);
  I := H + 1;
  if H = 0 then WriteLn;
  case H of
    1: WriteLn;
  end;
  I := Integer(H);
  I := P1;
  I := H2;
  I := H3;
  WriteLn(I);
end;

procedure Members;
var
  O: TFoo;
  B: TDesc;
begin
  O := TFoo.Create;
  O.M('a');
  WriteLn(O.G);
  B := TDesc.Create;
  B.V('a');
end;

procedure Values;
var
  O: TImpl;
  PR: ^TFR;
begin
  O := TImpl.Create;
  TakeR(O);
  PR := nil;
  TakeIntf(PR^);
end;

procedure Arguments;
begin
  TakeO(H);
  TakeO(H3);
  TakeL(H);
  TakeL(H3);
  PairO(1,
    H
    );
end;

procedure Nested;
  procedure Q(N: Integer); overload; begin end;
begin
  Q(1);
  Q('a');
end;

begin
  Correct;
  Calls;
  Names;
  Members;
  Values;
  Arguments;
  Nested;
end.
