program NearestClassOverloads;

{ Overloads of a class and of its ancestor that rank alike, as dcc64 37.0 chooses between them (TO-DO-PAS "Native
  Pascal: B.Get() Takes the Nearest Overload With Defaults"): the nearest class's, with parentheses and without, a
  parameter left to its default on either side (TA's Get and TB's Get(N: Integer = 5), TA's Put(N: Integer = 1) and
  TB's Put, TA's Two(A: Integer; B: Integer = 2) and TB's Two(A: Integer)), named bare in a descendant's method, through
  a descendant of the nearest class, a class method, a constructor beside TObject's, and an interface's beside its
  ancestor's; a better match in an ancestor still wins (TA's Four(Int64) for an Int64). Named alone as a value, cast and
  in parentheses too, the name calls the same overload (TO-DO-PAS "Native Pascal: E2251 for Two Overloads Called
  Without Arguments"). }

{$APPTYPE CONSOLE}

type
  TA = class
    function Get: Integer; overload;
    procedure Put(N: Integer = 1); overload;
    function Two(A: Integer; B: Integer = 2): Integer; overload;
    function Four(X: Int64): Integer; overload;
    class function Cls: Integer; overload;
  end;

  TB = class(TA)
    constructor Create(N: Integer = 9); overload;
    function Get(N: Integer = 5): Integer; overload;
    procedure Put; overload;
    function Two(A: Integer): Integer; overload;
    function Four(X: Integer; Y: Integer = 0): Integer; overload;
    class function Cls(N: Integer = 7): Integer; overload;
    procedure Bare;
  end;

  TC = class(TB)
  end;

  IA = interface
    function Get: Integer; overload;
  end;

  IB = interface(IA)
    function Get(N: Integer = 5): Integer; overload;
  end;

  TI = class(TInterfacedObject, IA, IB)
    function Get: Integer; overload;
    function Get(N: Integer = 5): Integer; overload;
  end;

function TA.Get: Integer; begin Result := 1; end;
procedure TA.Put(N: Integer); begin WriteLn('TA.Put ', N); end;
function TA.Two(A, B: Integer): Integer; begin Result := 100 + A + B; end;
function TA.Four(X: Int64): Integer; begin Result := 64; end;
class function TA.Cls: Integer; begin Result := 11; end;

constructor TB.Create(N: Integer); begin WriteLn('TB.Create ', N); end;
function TB.Get(N: Integer): Integer; begin Result := N; end;
procedure TB.Put; begin WriteLn('TB.Put'); end;
function TB.Two(A: Integer): Integer; begin Result := 200 + A; end;
function TB.Four(X, Y: Integer): Integer; begin Result := 32; end;
class function TB.Cls(N: Integer): Integer; begin Result := N; end;

procedure TB.Bare;
begin
  WriteLn(Get);
  WriteLn(Get());
  Put;
end;

function TI.Get: Integer; begin Result := 1; end;
function TI.Get(N: Integer): Integer; begin Result := N; end;

var
  B: TB;
  C: TC;
  O: TObject;
  I: IB;
  L: Int64;
  N: Integer;
begin
  B := TB.Create;
  WriteLn(B.Get());
  WriteLn(B.Get);
  N := B.Get;
  WriteLn(N);
  WriteLn(Integer(B.Get), ' ', (B.Get), ' ', B.Get + 1);
  B.Put;
  B.Put();
  WriteLn(B.Two(1));
  L := 3;
  WriteLn(B.Four(L));
  WriteLn(B.Four(3));
  WriteLn(TB.Cls);
  WriteLn(TB.Cls());
  B.Bare;
  C := TC.Create;
  WriteLn(C.Get());
  WriteLn(C.Get);
  O := TB.Create();
  O.Free;
  I := TI.Create;
  WriteLn(I.Get());
  WriteLn(I.Get);
  C.Free;
  B.Free;
end.

(* Output:
TB.Create 9
5
5
5
5 5 6
TB.Put
TB.Put
201
64
32
7
7
5
5
TB.Put
TB.Create 9
5
5
TB.Create 9
5
5
*)
