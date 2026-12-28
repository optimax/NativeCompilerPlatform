program NestedOpenArrayParameters;
{ A routine's open array parameter used in a routine nested in it, as dcc64 37.0 compiles it (TO-DO-PAS "Native Pascal:
  An Outer Routine's Open Array Parameter in a Nested Routine"): read, indexed, measured (Length, High, Low), given to a
  string, compared with a string, looped over by for-in, passed on to another open array parameter and by Slice, two
  routines deep; a const one's, a var one's (the nested routine's writes the caller's elements, a dynamic array's too), a
  value one's (the routine's own copy, the caller's elements unchanged), an array of const's, of records, strings and
  interfaces (a value one's copy released as the routine ends), of characters; two beside a value parameter; in a
  routine, a method, a class method and a unit's method and class method. dcc64's output, the same at -O0 and -O2. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils, NestedOpenArrayParametersUnit;

type
  TRec = record
    N: Integer;
    S: string;
  end;

  TBox = class
    Tag: string;
    procedure Show(const A: array of Integer);
    class function Sum(const A: array of Integer): Integer;
  end;

  IThing = interface
    function Name: string;
  end;

  TThing = class(TInterfacedObject, IThing)
    FName: string;
    constructor Create(const AName: string);
    destructor Destroy; override;
    function Name: string;
  end;

constructor TThing.Create(const AName: string);
begin
  FName := AName;
end;

destructor TThing.Destroy;
begin
  WriteLn('free ', FName);
  inherited;
end;

function TThing.Name: string;
begin
  Result := FName;
end;

function Total(const A: array of Integer): Integer;
var
  I: Integer;
begin
  Result := 0;
  for I := Low(A) to High(A) do Inc(Result, A[I]);
end;

procedure Given(const A: array of Char);
var
  S: string;
  procedure Inner;
  begin
    S := A;
    WriteLn('inner [', S, '] ', Length(A), ' ', High(A), ' ', Low(A));
    if Length(A) > 0 then WriteLn('first ', A[0], ' last ', A[High(A)], ' ', A = 'abc');
  end;
begin
  Inner;
  WriteLn('outer [', S, ']');
end;

procedure Values(A: array of Integer);
  procedure Bump;
  var
    I: Integer;
  begin
    for I := 0 to High(A) do A[I] := A[I] * 10;
  end;
  function Sum: Integer;
  begin
    Result := Total(A);
  end;
begin
  Bump;
  WriteLn('values ', Sum, ' ', A[0], ' ', Total(A));
end;

procedure Vars(var A: array of Integer);
  procedure Bump;
  var
    X: Integer;
    I: Integer;
  begin
    I := 0;
    for X in A do
    begin
      A[I] := X + 1;
      Inc(I);
    end;
  end;
begin
  Bump;
  A[0] := A[0] + 100;
end;

procedure Deep(const A: array of string);
  procedure Middle;
    procedure Innermost;
    var
      I: Integer;
    begin
      for I := 0 to High(A) do Write(A[I], ' ');
      WriteLn(Length(A));
    end;
  begin
    Innermost;
    WriteLn('middle ', A[High(A)]);
  end;
begin
  Middle;
end;

procedure Consts(const A: array of const);
  procedure Inner;
  var
    I: Integer;
  begin
    for I := 0 to High(A) do
      case A[I].VType of
        vtInteger: Write('i', A[I].VInteger, ' ');
        vtUnicodeString: Write('s', string(A[I].VUnicodeString), ' ');
        vtBoolean: Write('b', A[I].VBoolean, ' ');
      else
        Write('? ');
      end;
    WriteLn(Length(A));
  end;
begin
  Inner;
end;

procedure Recs(const A: array of TRec);
  function Names: string;
  var
    R: TRec;
  begin
    Result := '';
    for R in A do Result := Result + R.S + IntToStr(R.N);
  end;
begin
  WriteLn('recs ', Names);
end;

procedure Things(const A: array of IThing);
  procedure Inner;
  var
    I: Integer;
  begin
    for I := 0 to High(A) do Write(A[I].Name, ';');
    WriteLn;
  end;
begin
  Inner;
end;

procedure ValueThings(A: array of IThing);
  procedure Inner;
  begin
    WriteLn('vt ', A[0].Name, ' ', Length(A));
    A[0] := nil;
  end;
begin
  Inner;
  WriteLn('vt after ', A[0] = nil, ' ', A[1].Name);
end;

procedure TBox.Show(const A: array of Integer);
  procedure Inner;
  begin
    WriteLn(Tag, ' ', Length(A), ' ', Total(A), ' ', Sum(A));
  end;
begin
  Inner;
end;

class function TBox.Sum(const A: array of Integer): Integer;
  function Twice: Integer;
  begin
    Result := 2 * Total(A);
  end;
begin
  Result := Twice;
end;

procedure Ansi(const AA: array of AnsiChar; const W: array of Char);
  procedure Inner;
  var
    S: AnsiString;
  begin
    S := AA;
    WriteLn('ansi [', S, '] [', W, '] ', AA = 'pq');
  end;
begin
  Inner;
end;

procedure Sliced(const A: array of Integer);
  procedure Inner;
  begin
    WriteLn('slice ', Total(Slice(A, 2)));
  end;
begin
  Inner;
end;

procedure Both(const A, B: array of Integer; N: Integer);
  function Mixed(K: Integer): Integer;
  begin
    Result := A[K] * B[K] + N;
  end;
begin
  WriteLn('both ', Mixed(0), ' ', Mixed(High(A)), ' ', Length(B));
end;

var
  N: array[0..2] of Integer;
  D: array of Integer;
  R: array[0..1] of TRec;
  Box: TBox;
  T1, T2, T3: IThing;
  Counter: TCounter;
begin
  Given(['a', 'b', 'c']);
  Given([]);
  N[0] := 1; N[1] := 2; N[2] := 3;
  Values(N);
  WriteLn('caller ', N[0]);
  Vars(N);
  WriteLn('vars ', N[0], ' ', N[1], ' ', N[2]);
  D := [5, 6];
  Vars(D);
  WriteLn('dyn ', D[0], ' ', D[1]);
  Deep(['x', 'y', 'z']);
  Consts([1, 'two', True]);
  R[0].N := 1; R[0].S := 'r'; R[1].N := 2; R[1].S := 's';
  Recs(R);
  T1 := TThing.Create('one');
  T2 := TThing.Create('two');
  Things([T1, T2]);
  ValueThings([T1, T2]);
  WriteLn('T1 ', T1 <> nil);
  T3 := TThing.Create('three');
  ValueThings([T3, T2]);
  WriteLn('T3 ', T3 <> nil);
  T3 := nil;
  Box := TBox.Create;
  Box.Tag := 'box';
  Box.Show([1, 2, 3]);
  WriteLn(TBox.Sum([4, 5]));
  Box.Free;
  Ansi(['p', 'q'], ['p', 'q']);
  Sliced([7, 8, 9]);
  Both([1, 2, 3], [4, 5, 6], 10);
  Counter := TCounter.Create;
  Counter.Count([3, 1, 2]);
  WriteLn(Counter.Largest, ' ', TCounter.Joined(['u', 'v']));
  Counter.Free;
  T1 := nil;
  T2 := nil;
end.
(* Output:
inner [abc] 3 2 0
first a last c TRUE
outer [abc]
inner [] 0 -1 0
outer []
values 60 10 60
caller 1
vars 102 3 4
dyn 106 7
x y z 3
middle z
i1 stwo bTRUE 3
recs r1s2
one;two;
vt one 2
vt after TRUE two
T1 TRUE
vt three 2
vt after TRUE two
T3 TRUE
free three
box 3 6 12
18
ansi [pq] [pq] TRUE
slice 15
both 14 28 3
3 u2v2
free one
free two
*)
