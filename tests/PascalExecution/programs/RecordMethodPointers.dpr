program RecordMethodPointers;
{ Method pointers and method references of a record's methods, as dcc64 37.0 makes them (TO-DO-PAS "Native Pascal: A
  Record's Method Taking Self as a Procedural Value"): the pointer holds the record's address (TMethod.Data), so a field
  changed after it is made is seen, and its code is @TRec.Show (TMethod.Code); made of a global, Self.Show and a bare name
  in the record's method, a with statement's record, a pointer's target, an array's element, an object's field, a var and
  a const parameter, a function's result kept until the routine's end and a method's result; an overload chosen by the
  type; a procedure and a function; passed as an argument; two pointers of one record and of two compared through TMethod;
  a TMethod made back into a method pointer; a record holding a string; a record helper's method for Integer; a generic
  record's instance's method, named outside and in its method; a reference to a function made of a record's method and of
  its method pointer. dcc64 37.0's output, at -O0 and -O2. Written for these checks. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils;

type
  TShow = function(N: Integer): string of object;
  TProcM = procedure of object;
  TGet = function: string of object;
  TIntF = function: Integer of object;
  TRefShow = reference to function(N: Integer): string;

  TRec = record
    A: Integer;
    function Show(N: Integer): string; overload;
    function Show(const S: string): string; overload;
    procedure Bump;
    function Taken: TShow;
    procedure Run;
  end;
  PRec = ^TRec;

  TPlainRec = record
    A: Integer;
    function Show(N: Integer): string;
  end;
  PPlainRec = ^TPlainRec;

  THolder = class
    R: TRec;
  end;

  TRecS = record
    S: string;
    function Get: string;
  end;

  TBox<T> = record
    V: T;
    function Get: string;
    function Taken: TGet;
  end;

  TIntHelper = record helper for Integer
    function Twice: Integer;
  end;

function TRec.Show(N: Integer): string;
begin
  Result := IntToStr(A) + ':' + IntToStr(N);
end;

function TRec.Show(const S: string): string;
begin
  Result := IntToStr(A) + '/' + S;
end;

procedure TRec.Bump;
begin
  Inc(A);
end;

function TRec.Taken: TShow;
begin
  Result := Self.Show;
end;

procedure TRec.Run;
var
  P: TShow;
  B: TProcM;
begin
  P := Show;
  WriteLn('run ', P(1));
  B := Bump;
  B;
  WriteLn('run bumped ', A, ' ', P(2));
  WriteLn('run data ', TMethod(P).Data = @Self);
end;

function TPlainRec.Show(N: Integer): string;
begin
  Result := IntToStr(A) + ':' + IntToStr(N);
end;

function TRecS.Get: string;
begin
  Result := 'S=' + S;
end;

function TBox<T>.Get: string;
begin
  Result := 'box ' + IntToStr(SizeOf(V));
end;

function TBox<T>.Taken: TGet;
begin
  Result := Get;
end;

function TIntHelper.Twice: Integer;
begin
  Result := Self * 2;
end;

function Make(N: Integer): TRec;
begin
  Result.A := N;
end;

procedure UseConst(const R: TRec);
var
  P: TShow;
begin
  P := R.Show;
  WriteLn('const ', P(3), ' ', TMethod(P).Data = @R);
end;

procedure ByVar(var V: TRec);
var
  P: TShow;
begin
  P := V.Show;
  V.A := 77;
  WriteLn('var ', P(1), ' ', TMethod(P).Data = @V);
end;

function CallIt(P: TShow; N: Integer): string;
begin
  Result := P(N);
end;

function Through(const G: TRefShow; N: Integer): string;
begin
  Result := G(N);
end;

procedure Pointers;
var
  PR: PPlainRec;
  P: function(N: Integer): string of object;
begin
  New(PR);
  PR^.A := 3;
  P := PR^.Show;
  PR^.A := 4;
  WriteLn('target ', P(5), ' ', TMethod(P).Data = PR);
  Dispose(PR);
end;

var
  R, Q: TRec;
  Arr: array[1..2] of TRec;
  O: THolder;
  RS: TRecS;
  P, P2: TShow;
  B: TProcM;
  G: TGet;
  F: TIntF;
  Ref: TRefShow;
  M: TMethod;
  I: Integer;
  BI: TBox<Integer>;
  BB: TBox<Byte>;

begin
  try
    R.A := 10;
    P := R.Show;
    WriteLn(P(5));
    R.A := 11;
    WriteLn(P(6));
    M := TMethod(P);
    WriteLn(M.Data = @R, ' ', M.Code = @TRec.Show);
    R.A := 12;
    P2 := TShow(M);
    WriteLn('back ', P2(7));
    B := R.Bump;
    B;
    B;
    WriteLn(R.A);
    R.Run;
    WriteLn(R.A);
    P := R.Taken();
    R.A := 20;
    WriteLn(P(7));
    Q.A := 30;
    UseConst(Q);
    P := Make(40).Show;
    WriteLn(P(8));
    WriteLn(Assigned(P));
    R.A := 1;
    with R do
      P := Show;
    WriteLn('with ', P(2), ' ', TMethod(P).Data = @R);
    Pointers;
    Arr[2].A := 6;
    P := Arr[2].Show;
    WriteLn('element ', P(7), ' ', TMethod(P).Data = @Arr[2]);
    O := THolder.Create;
    O.R.A := 9;
    P := O.R.Show;
    WriteLn('field ', TMethod(P).Data = @O.R, ' ', P(1));
    O.Free;
    ByVar(R);
    WriteLn(R.A);
    P := R.Show;
    P2 := R.Show;
    WriteLn('same ', TMethod(P).Code = TMethod(P2).Code, ' ', TMethod(P).Data = TMethod(P2).Data, ' ', @P = @P2);
    P2 := Arr[2].Show;
    WriteLn('other ', TMethod(P).Code = TMethod(P2).Code, ' ', TMethod(P).Data = TMethod(P2).Data);
    WriteLn('given ', CallIt(R.Show, 8));
    RS.S := 'abc';
    G := RS.Get;
    RS.S := 'def';
    WriteLn(G(), ' ', TMethod(G).Data = @RS);
    I := 21;
    F := I.Twice;
    I := 22;
    WriteLn('helper ', F(), ' ', TMethod(F).Data = @I);
    BI.V := 1;
    G := BI.Get;
    WriteLn(G(), ' ', TMethod(G).Data = @BI);
    G := BB.Taken();
    WriteLn(G(), ' ', TMethod(G).Data = @BB);
    R.A := 1;
    Ref := R.Show;
    R.A := 2;
    WriteLn('ref ', Ref(3));
    WriteLn('ref given ', Through(R.Show, 6));
    Ref := Make(7).Show;
    WriteLn('ref temporary ', Ref(8));
    P := R.Show;
    Ref := P;
    R.A := 9;
    WriteLn('ref of pointer ', Ref(10));
    G := nil;
    WriteLn(Assigned(G));
  except
    on E: Exception do WriteLn(E.ClassName, ': ', E.Message);
  end;
end.

(* Output:
10:5
11:6
TRUE TRUE
back 12:7
14
run 14:1
run bumped 15 15:2
run data TRUE
15
20:7
const 30:3 TRUE
40:8
TRUE
with 1:2 TRUE
target 4:5 TRUE
element 6:7 TRUE
field TRUE 9:1
var 77:1 TRUE
77
same TRUE TRUE TRUE
other TRUE FALSE
given 77:8
S=def TRUE
helper 44 TRUE
box 4 TRUE
box 1 TRUE
ref 2:3
ref given 2:6
ref temporary 7:8
ref of pointer 9:10
FALSE
*)
