program RelatedMethodLines;

{ The lines of an E2251's related methods where dcc64 37.0's flood control leaves the E2251 out (TO-DO-PAS "Native
  Pascal: E2494 Lines and W1057 or W1058 Beside E2251"): E2494 at each overload that ties, at its declaration in its
  type for a method, at its implementation for a routine declared forward, written as dcc64 writes it (its kind, its
  name after its types', its parameters' modifiers and types, its result). An E2251 let through gives no such line here,
  and a W1057 after it where the argument converts to the first of those that tie as dcc64 warns of it. }

{$APPTYPE CONSOLE}

type
  TFoo = class
    procedure M(A: Integer; B: Double); overload;
    procedure M(A: Double; B: Integer); overload;
    class function CF(var A: Integer; const B: string; C: Double): Integer; overload;
    class function CF(var A: Integer; const B: string; C: Integer): Int64; overload;
    type
      TIn = class
        procedure N(A: Integer; B: Double); overload;
        procedure N(A: Double; B: Integer); overload;
      end;
  end;

procedure TFoo.M(A: Integer; B: Double); begin end;
procedure TFoo.M(A: Double; B: Integer); begin end;
class function TFoo.CF(var A: Integer; const B: string; C: Double): Integer; begin Result := 0 end;
class function TFoo.CF(var A: Integer; const B: string; C: Integer): Int64; begin Result := 0 end;
procedure TFoo.TIn.N(A: Integer; B: Double); begin end;
procedure TFoo.TIn.N(A: Double; B: Integer); begin end;

procedure Amb(A: Integer; B: Double); overload; begin end;
procedure Amb(A: Double; B: Integer); overload; begin end;
procedure Three(A: Integer; B: Double); overload; begin end;
procedure Three(A: Double; B: Integer); overload; begin end;
procedure Three(A, B: string); overload; begin end;
procedure Fwd(A: Integer; B: Double); overload; forward;
procedure Fwd(A: Double; B: Integer); overload; forward;
procedure Fwd(A: Integer; B: Double); begin end;
procedure Fwd(A: Double; B: Integer); begin end;
procedure Untyped(var A; const B; X: array of const; P: Integer; Q: Double); overload; begin end;
procedure Untyped(var A; const B; X: array of const; P: Double; Q: Integer); overload; begin end;
function Ptr(P: Integer; Q: Double): PChar; overload; begin Result := nil end;
function Ptr(P: Double; Q: Integer): NativeInt; overload; begin Result := 0 end;
procedure UR(const S: UTF8String); overload; begin end;
procedure UR(const S: RawByteString); overload; begin end;
procedure RU(const S: RawByteString); overload; begin end;
procedure RU(const S: UTF8String); overload; begin end;

var
  I: Integer;
  S: string;
  A: AnsiString;
  O: TFoo;
  N: TFoo.TIn;
begin
  Amb(I, I);
  I := 'a';Amb(I,I);
  I := 'a';Three(I,I);
  I := 'a';O.M(I,I);
  I := 'a';N.N(I,I);
  I := 'a';Fwd(I,I);
  I := 'a';Ptr(I,I);
  O.CF(I, S, 5000000000);
  I := 'a';Untyped(I,I,[1],I,I);
  UR(A);
  RU(A);
  UR(S);
end.
