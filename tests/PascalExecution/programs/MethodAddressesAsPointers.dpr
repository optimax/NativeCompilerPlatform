program MethodAddressesAsPointers;
{ A static class method's and a record method's address as a Pointer (TO-DO-PAS "Native Pascal: A Static Class Method's
  and a Record Method's Address as a Pointer"), as dcc64 37.0 gives them: @O.SM, @TFoo.SM, Addr(TFoo.SM), @TRec.RSM and
  @R.RSM of static methods, code a plain procedural type calls as a routine's; @TRec.RM and @TRec.RF of a record's
  methods, code that takes Self first, the record's address (TRM(P)(@R)), a var parameter after it; equal for one method
  however named; and a TMethod whose code is a record method's address and whose data is the record's, called through a
  method pointer, of a string's and a 24-byte record's result, which the method takes after Self. }

{$APPTYPE CONSOLE}

type
  TFoo = class
    class procedure SM(X: Integer); static;
    class function SS(const T: string): string; static;
  end;

  TBig = record
    X, Y, Z: Int64;
  end;

  TRec = record
    A: Integer;
    S: string;
    procedure RM;
    function RF(X: Integer): Integer;
    function RS(N: Integer): string;
    function RB(N: Integer): TBig;
    procedure Bump(var V: Integer; K: Integer);
    class procedure RSM(X: Integer); static;
    class function RSS(N: Integer): string; static;
  end;

  TProcI = procedure(X: Integer);
  TStrI = function(N: Integer): string;
  TStrS = function(const T: string): string;
  TRM = procedure(Self: Pointer);
  TRF = function(Self: Pointer; X: Integer): Integer;
  TBump = procedure(Self: Pointer; var V: Integer; K: Integer);
  TMS = function(N: Integer): string of object;
  TMB = function(N: Integer): TBig of object;

class procedure TFoo.SM(X: Integer); begin Writeln('SM ', X); end;
class function TFoo.SS(const T: string): string; begin Result := 'SS ' + T; end;
procedure TRec.RM; begin Writeln('RM ', A, ' ', S); end;
function TRec.RF(X: Integer): Integer; begin Result := A + X; end;
function TRec.RS(N: Integer): string; begin Result := S + '/' + Chr(Ord('0') + N) + '/' + Chr(Ord('0') + A); end;
function TRec.RB(N: Integer): TBig; begin Result.X := A; Result.Y := N; Result.Z := A * N; end;
procedure TRec.Bump(var V: Integer; K: Integer); begin V := V + K * A; end;
class procedure TRec.RSM(X: Integer); begin Writeln('RSM ', X); end;
class function TRec.RSS(N: Integer): string; begin Result := 'RSS ' + Chr(Ord('0') + N); end;

var
  P, Q: Pointer;
  O: TFoo;
  R: TRec;
  B: TBig;
  V: Integer;
  M: TMethod;
begin
  O := TFoo.Create;
  R.A := 42;
  R.S := 'rec';
  P := @O.SM;
  TProcI(P)(1);
  P := @TFoo.SM;
  TProcI(P)(2);
  Q := Addr(TFoo.SM);
  Writeln(P = Q, ' ', @O.SM = @TFoo.SM);
  P := @TFoo.SS;
  Writeln(TStrS(P)('x'));
  P := @TRec.RSM;
  TProcI(P)(3);
  P := @R.RSM;
  TProcI(P)(4);
  P := @TRec.RSS;
  Writeln(TStrI(P)(5));
  P := @TRec.RM;
  TRM(P)(@R);
  Writeln(P = @TRec.RM, ' ', P = Addr(TRec.RM), ' ', P = @TRec.RF);
  P := @TRec.RF;
  Writeln(TRF(P)(@R, 8));
  R.A := 3;
  P := @TRec.Bump;
  V := 10;
  TBump(P)(@R, V, 2);
  Writeln(V);
  M.Code := @TRec.RS;
  M.Data := @R;
  Writeln(TMS(M)(6));
  M.Code := @TRec.RB;
  B := TMB(M)(2);
  Writeln(B.X, ' ', B.Y, ' ', B.Z);
  Writeln(Assigned(P), ' ', M.Code = @TRec.RB);
  O.Free;
end.

(* Output:
SM 1
SM 2
TRUE TRUE
SS x
RSM 3
RSM 4
RSS 5
RM 42 rec
TRUE TRUE FALSE
50
16
rec/6/3
3 2 6
TRUE TRUE
*)
