program NestedConstParameters;
{ A const parameter that a nested routine uses, read in place through the frame, as dcc64 37.0 reads it, counted neither
  when the routine starts nor when the nested routine reads it (TO-DO-PAS "Native Pascal: A Const Interface Parameter a
  Nested Routine Uses"): an interface read by a nested routine, by one two levels down, by the routine and its nested
  routine both, by a method's nested routine, compared, copied into a local of the nested routine, and passed on from it to
  a const and to a value parameter (the value one's routine holds it, as it holds any it names); one an anonymous method
  captures too, which its frame holds a copy of, counted once as dcc64 counts it. A const string's count inside the nested
  routines, and the values of const parameters of other types read two levels down, in a recursive routine, in a class
  helper's and a record helper's method. The arguments are locals, since a global given to a const parameter is a case of
  its own. Each _AddRef and _Release writes the count it leaves. Written for these checks. }

{$APPTYPE CONSOLE}

uses
  SysUtils;

type
  IFoo = interface
    ['{1F2E3D4C-5B6A-4978-8695-A4B3C2D1E0F1}']
    function Value: Integer;
  end;

  TLog = class(TInterfacedObject, IFoo)
    function _AddRef: Integer; stdcall;
    function _Release: Integer; stdcall;
    function Value: Integer;
  end;

  TC = class
    procedure M(const I: IFoo);
  end;

  TRef = reference to procedure;

  TSmall = record
    A, B: SmallInt;
  end;

  TEight = record
    A, B: Integer;
  end;

  TSet = set of 0..15;
  TInts = array of Integer;
  TFunc = reference to function: Integer;

  THelped = class
    N: Integer;
  end;

  THelper = class helper for THelped
    function Twice(const K: Integer; const S: string): string;
  end;

  TPoint2 = record
    X, Y: Integer;
  end;

  TPointHelper = record helper for TPoint2
    function Sum(const K: Integer; const S: string): string;
  end;

var
  G: IFoo;

function TLog._AddRef: Integer;
begin
  Result := inherited _AddRef;
  Writeln('    +', Result);
end;

function TLog._Release: Integer;
begin
  Writeln('    -', RefCount - 1);
  Result := inherited _Release;
end;

function TLog.Value: Integer;
begin
  Result := RefCount;
end;

procedure TakeConst(const I: IFoo);
begin
  Writeln('    takeconst ', I.Value);
end;

procedure TakeValue(I: IFoo);
begin
  Writeln('    takevalue ', I.Value);
end;

procedure Reads(const I: IFoo);

  procedure Inner;
  begin
    Writeln('   inner ', I.Value);
  end;

begin
  Writeln('   body');
  Inner;
  Writeln('   end body');
end;

procedure Deeper(const I: IFoo);

  procedure Inner;

    procedure Inner2;
    begin
      Writeln('   inner2 ', I.Value);
    end;

  begin
    Inner2;
  end;

begin
  Inner;
end;

procedure Both(const I: IFoo);

  procedure Inner;
  begin
    Writeln('   inner ', I.Value);
  end;

begin
  Writeln('   outer ', I.Value);
  Inner;
  Writeln('   outer again ', I.Value);
end;

procedure TC.M(const I: IFoo);

  procedure Inner;
  begin
    Writeln('   method inner ', I.Value);
  end;

begin
  Inner;
end;

procedure Passes(const I: IFoo);

  procedure Inner;
  begin
    Writeln('   passes inner');
    TakeConst(I);
    TakeValue(I);
    Writeln('   passes inner end');
  end;

begin
  Inner;
end;

procedure Compares(const I: IFoo);

  procedure Inner;
  begin
    Writeln('   compares ', I <> nil, ' ', I = G);
  end;

begin
  Inner;
end;

procedure Copies(const I: IFoo);

  procedure Inner;
  var
    J: IFoo;
  begin
    J := I;
    Writeln('   copies ', J.Value);
  end;

begin
  Inner;
end;

procedure Captured(const I: IFoo);

  procedure Inner;
  begin
    Writeln('   nested beside anonymous ', I.Value);
  end;

var
  P: TRef;
begin
  Inner;
  P := procedure begin Writeln('   anonymous ', I.Value); end;
  P;
end;

procedure Strings(const S: string);

  procedure Inner;

    procedure Inner2;
    var
      T: string;
    begin
      Writeln('   inner2 ', S, ' ', StringRefCount(S));
      T := S;
      Writeln('   copied ', StringRefCount(S));
    end;

  begin
    Writeln('   inner ', S, ' ', StringRefCount(S));
    Inner2;
  end;

begin
  Writeln('   outer ', StringRefCount(S));
  Inner;
  Writeln('   outer again ', StringRefCount(S));
end;

procedure Values(const I: Integer; const D: Double; const R: TSmall; const E: TEight; const St: TSet; const A: TInts;
  const F: TFunc; const C: Char; const P: Pointer);

  procedure Inner;

    procedure Inner2;
    begin
      Writeln('   inner2 ', I, ' ', D:0:2, ' ', R.A, ',', R.B, ' ', E.A, ',', E.B, ' ', 5 in St, ' ', Length(A), ' ', A[1], ' ', F(), ' ', C, ' ', P = nil);
    end;

  begin
    Writeln('   inner ', I, ' ', D:0:2, ' ', R.A, ',', R.B, ' ', E.A, ',', E.B, ' ', 5 in St, ' ', Length(A), ' ', A[1], ' ', F(), ' ', C, ' ', P = nil);
    Inner2;
  end;

begin
  Inner;
  Writeln('   outer ', I, ' ', A[2]);
end;

procedure Recurse(const N: Integer; const S: string);

  procedure Show;
  begin
    Writeln('   level ', N, ' ', S, ' ', StringRefCount(S));
  end;

begin
  Show;
  if N > 0 then Recurse(N - 1, S + IntToStr(N));
  Show;
end;

function THelper.Twice(const K: Integer; const S: string): string;

  function Inner: string;
  begin
    Result := S + IntToStr(K * 2 + N) + ' ' + IntToStr(StringRefCount(S));
  end;

begin
  Result := Inner;
end;

function TPointHelper.Sum(const K: Integer; const S: string): string;

  function Inner: string;
  begin
    Result := S + IntToStr(X + Y + K) + ' ' + IntToStr(StringRefCount(S));
  end;

begin
  Result := Inner;
end;

procedure Interfaces;
var
  K: IFoo;
  C: TC;
begin
  K := TLog.Create;
  G := K;
  Writeln('Reads');
  Reads(K);
  Writeln('Deeper');
  Deeper(K);
  Writeln('Both');
  Both(K);
  Writeln('Method');
  C := TC.Create;
  C.M(K);
  C.Free;
  Writeln('Passes');
  Passes(K);
  Writeln('Compares');
  Compares(K);
  Writeln('Copies');
  Copies(K);
  Writeln('Captured');
  Captured(K);
  Writeln('end');
  G := nil;
end;

procedure Others;
var
  S: string;
  R: TSmall;
  E: TEight;
  A: TInts;
  F: TFunc;
  H: THelped;
  Pt: TPoint2;
begin
  S := 'text' + IntToStr(4);
  Writeln('Strings');
  Strings(S);
  R.A := 3; R.B := 4;
  E.A := 5; E.B := 6;
  A := TInts.Create(10, 20, 30);
  F := function: Integer begin Result := 42; end;
  Writeln('Values');
  Values(7, 2.5, R, E, [1, 5], A, F, 'z', nil);
  Writeln('Recurse');
  Recurse(2, S);
  H := THelped.Create;
  H.N := 1;
  Writeln('Class helper ', H.Twice(5, S));
  H.Free;
  Pt.X := 1; Pt.Y := 2;
  Writeln('Record helper ', Pt.Sum(3, S));
end;

begin
  Interfaces;
  Others;
end.

(* Output:
    +1
    +2
Reads
   body
   inner 2
   end body
Deeper
   inner2 2
Both
   outer 2
   inner 2
   outer again 2
Method
   method inner 2
Passes
   passes inner
    takeconst 2
    +3
    takevalue 3
    -2
   passes inner end
Compares
   compares TRUE TRUE
Copies
    +3
   copies 3
    -2
Captured
    +3
   nested beside anonymous 3
   anonymous 3
    -2
end
    -1
    -0
Strings
   outer 1
   inner text4 1
   inner2 text4 1
   copied 2
   outer again 1
Values
   inner 7 2.50 3,4 5,6 TRUE 3 20 42 z TRUE
   inner2 7 2.50 3,4 5,6 TRUE 3 20 42 z TRUE
   outer 7 30
Recurse
   level 2 text4 1
   level 1 text42 1
   level 0 text421 1
   level 0 text421 1
   level 1 text42 1
   level 2 text4 1
Class helper text411 1
Record helper text46 1
*)
