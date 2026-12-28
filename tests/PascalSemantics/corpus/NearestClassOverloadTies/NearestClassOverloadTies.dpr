program NearestClassOverloadTies;

{ Overloads of a class and of its ancestors where dcc64 37.0 takes none of the nearest class (TO-DO-PAS "Native
  Pascal: B.Get() Takes the Nearest Overload With Defaults"): two of the nearest class that rank alike (C.One(1) of
  TC's One(N; M = 0) and One(N; S = '')), and two of different classes each better on an argument (B.Cross(1, 1) of
  TA's Cross(Integer, Double) and TB's Cross(Double, Integer)), E2251 as dcc64 reports them; TA's One(N) beside TC's,
  which ranks alike, is not the nearest class's. }

{$APPTYPE CONSOLE}

type
  TA = class
    function Cross(X: Integer; Y: Double): Integer; overload;
    function One(N: Integer): Integer; overload;
  end;

  TB = class(TA)
    function Cross(X: Double; Y: Integer): Integer; overload;
  end;

  TC = class(TB)
    function One(N: Integer; M: Integer = 0): Integer; overload;
    function One(N: Integer; const S: string = ''): Integer; overload;
  end;

function TA.Cross(X: Integer; Y: Double): Integer; begin Result := 1; end;
function TA.One(N: Integer): Integer; begin Result := 1; end;
function TB.Cross(X: Double; Y: Integer): Integer; begin Result := 2; end;
function TC.One(N, M: Integer): Integer; begin Result := 2; end;
function TC.One(N: Integer; const S: string): Integer; begin Result := 3; end;

var
  B: TB;
  C: TC;
begin
  B := TB.Create;
  C := TC.Create;
  WriteLn(B.Cross(1, 1));
  WriteLn(C.One(1));
  WriteLn(C.One(1, 2));
  WriteLn(C.One(1, 'a'));
end.
