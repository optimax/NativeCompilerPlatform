program ListFunctionsCalled;
{ A function's name and a function's procedural value in a bracketed list, as dcc64 37.0 takes them (TO-DO-PAS "Native
  Pascal: A Function's Name in a Bracketed List of Procedural Values, and a Set Given an Enumeration's List, as dcc64",
  its probes): a procedural value is its call to an open or a dynamic array of another type and in an assignment's list;
  among overloads where a dynamic array is one of them, a function's name or value is its call to each, an open array of
  its procedural type too; among open arrays alone the value itself before its call. Written for these checks. }
{$APPTYPE CONSOLE}

type
  TFunc = function: Integer;
  TByteSet = set of Byte;

function G: Integer; begin Result := 7; end;

procedure TakeDI(const A: TArray<Integer>); begin Writeln('DI ', A[0]); end;
procedure TakeOI(const A: array of Integer); begin Writeln('OI ', A[0]); end;
procedure B2(const A: array of TFunc); overload; begin Writeln('B2 open func'); end;
procedure B2(const A: TArray<Integer>); overload; begin Writeln('B2 dyn int ', A[0]); end;
procedure BA(const A: TArray<TFunc>); overload; begin Writeln('BA dyn func'); end;
procedure BA(const S: TByteSet); overload; begin Writeln('BA set ', 7 in S); end;
procedure T1(const A: array of TFunc); overload; begin Writeln('T1 func'); end;
procedure T1(const A: array of Integer); overload; begin Writeln('T1 int ', A[0]); end;
procedure T2(const A: array of TFunc); overload; begin Writeln('T2 func'); end;
procedure T2(I: Integer); overload; begin Writeln('T2 int'); end;
procedure T6(const A: TArray<TFunc>); overload; begin Writeln('T6 dyn func'); end;
procedure T6(const A: TArray<Integer>); overload; begin Writeln('T6 int ', A[0]); end;

var
  F: TFunc;
  AI: TArray<Integer>;

begin
  F := G;
  TakeDI([F]);
  TakeOI([F]);
  AI := [F, G];
  Writeln(AI[0], ' ', AI[1]);
  B2([G]);
  B2([F]);
  BA([G]);
  BA([F]);
  T1([G]);
  T1([F]);
  T2([G]);
  T6([G]);
  T6([F]);
end.

(* Output:
DI 7
OI 7
7 7
B2 dyn int 7
B2 dyn int 7
BA set TRUE
BA set TRUE
T1 int 7
T1 func
T2 func
T6 int 7
T6 int 7
*)
