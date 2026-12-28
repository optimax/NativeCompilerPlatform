program CapturedManagedRecords;
{ A custom managed record (Initialize, Finalize and Assign that log) that a nested routine uses or an anonymous method
  captures, as dcc64 37.0 compiles it (TO-DO-PAS "Native Pascal: A Custom Managed Record Captured by an Anonymous Method or
  Used by a Nested Routine, as dcc64"). A nested routine: the outer routine's local, value parameter (its own copy) and
  Result are its own, begun and ended where they would be without it, read, assigned, passed on (by value, const and var)
  and given a call's result, which a call in the outer routine gives the variable itself and a call in the nested routine
  through a temporary and Assign; a value parameter only nested routines use finalized after the others the routine copies,
  in the reverse of the order they first name them. An anonymous method: what it captures is a field of its frame, begun
  when the routine makes the frame (after its value parameters' copies and its other managed locals), the last captured
  first, a captured value or const parameter then assigned its copy, in the parameters' order; ended when the frame goes,
  after the routine's other managed locals and before its value parameters' copies, or when the last method holding it
  goes (returned, kept in a global), the frame it was given first, then its own, the first captured first; an inline
  variable so too, neither begun where it is declared nor ended at its block's end; a with statement's call kept for the
  method read in its temporary while the routine runs. A record holding one, a static array of them, methods, a generic
  method's T. Every line is dcc64 37.0's output, at -$O- and -$O+ alike. }
{$APPTYPE CONSOLE}
uses
  System.SysUtils;

type
  TR = record
    V: Integer;
    class operator Initialize(out Dest: TR);
    class operator Finalize(var Dest: TR);
    class operator Assign(var Dest: TR; const [ref] Src: TR);
  end;

  THolder = record
    Tag: Integer;
    R: TR;
  end;

  TArr = array[0..1] of TR;

  TProcRef = reference to procedure;
  TFuncRef = reference to function: Integer;
  TRProc = reference to procedure(R: TR);

  TRunner = class
    Name: string;
    procedure Run(Q: TR);
    procedure Nested;
  end;

  TBox = record
    N: Integer;
    procedure Run;
  end;

  TGen = class
    class procedure Keep<T>(const X: T);
    class procedure Use<T>(X: T);
  end;

var
  Serial: Integer;
  Log: string;
  Kept: TProcRef;
  Kept2: TProcRef;

procedure Note(const S: string);
begin
  if Log <> '' then
    Log := Log + ' ';
  Log := Log + S;
end;

procedure Show(const Title: string);
begin
  WriteLn(Title, ': ', Log);
  Log := '';
end;

class operator TR.Initialize(out Dest: TR);
begin
  Inc(Serial);
  Dest.V := Serial * 10;
  Note('I' + IntToStr(Dest.V));
end;

class operator TR.Finalize(var Dest: TR);
begin
  Note('F' + IntToStr(Dest.V));
end;

class operator TR.Assign(var Dest: TR; const [ref] Src: TR);
begin
  Note('A' + IntToStr(Dest.V) + '<' + IntToStr(Src.V));
  Dest.V := Src.V;
end;

function MakeR(N: Integer): TR;
begin
  Note('MakeR' + IntToStr(N) + ':' + IntToStr(Result.V));
  Result.V := Result.V + N;
end;

procedure ByVal(R: TR);
begin
  Note('ByVal' + IntToStr(R.V));
end;

procedure ByConst(const R: TR);
begin
  Note('ByConst' + IntToStr(R.V));
end;

procedure ByVar(var R: TR);
begin
  Note('ByVar' + IntToStr(R.V));
  R.V := R.V + 1;
end;

function Twice(const R: TR): TR;
begin
  Note('Twice' + IntToStr(R.V) + ':' + IntToStr(Result.V));
  Result.V := R.V * 2;
end;

{ Nested routines. }

procedure NestedLocalRead;
var
  L: TR;

  procedure Inner;
  begin
    Note('in' + IntToStr(L.V));
  end;

begin
  Note('start');
  Inner;
  Note('end');
end;

procedure NestedLocalAssigned;
var
  L, M: TR;

  procedure Inner;
  begin
    L := M;
    Note('in' + IntToStr(L.V));
  end;

begin
  Note('start');
  Inner;
  Note('end' + IntToStr(L.V));
end;

procedure NestedLocalGivenCall;
var
  L: TR;

  procedure Inner;
  begin
    L := MakeR(3);
    Note('in' + IntToStr(L.V));
  end;

begin
  Note('start');
  Inner;
  Note('end' + IntToStr(L.V));
end;

procedure NestedLocalGivenCallNamed;
var
  L: TR;

  procedure Inner;
  begin
    L := Twice(L);
    Note('in' + IntToStr(L.V));
  end;

begin
  Note('start');
  Inner;
  Note('end' + IntToStr(L.V));
end;

procedure NestedLocalGivenInOuter;
var
  L: TR;

  procedure Inner;
  begin
    Note('in' + IntToStr(L.V));
  end;

begin
  Note('start');
  L := MakeR(4);
  Inner;
  Note('end');
end;

procedure NestedLocalPassedOn;
var
  L: TR;

  procedure Inner;
  begin
    ByVal(L);
    ByConst(L);
    ByVar(L);
    Note('in' + IntToStr(L.V));
  end;

begin
  Note('start');
  Inner;
  Note('end' + IntToStr(L.V));
end;

procedure NestedParamRead(P: TR);

  procedure Inner;
  begin
    Note('in' + IntToStr(P.V));
  end;

begin
  Note('start' + IntToStr(P.V));
  Inner;
  Note('end');
end;

procedure NestedParamAssigned(P: TR);
var
  M: TR;

  procedure Inner;
  begin
    P := M;
    Note('in' + IntToStr(P.V));
  end;

begin
  Note('start' + IntToStr(P.V));
  Inner;
  Note('end' + IntToStr(P.V));
end;

procedure NestedParamGivenCall(P: TR);

  procedure Inner;
  begin
    P := MakeR(5);
    Note('in' + IntToStr(P.V));
  end;

begin
  Note('start' + IntToStr(P.V));
  Inner;
  Note('end' + IntToStr(P.V));
end;

procedure NestedParamPassedOn(P: TR);

  procedure Inner;
  begin
    ByVal(P);
    ByConst(P);
    ByVar(P);
  end;

begin
  Note('start' + IntToStr(P.V));
  Inner;
  Note('end' + IntToStr(P.V));
end;

procedure NestedConstParamRead(const P: TR);

  procedure Inner;
  begin
    Note('in' + IntToStr(P.V));
    ByVal(P);
  end;

begin
  Note('start' + IntToStr(P.V));
  Inner;
  Note('end');
end;

procedure NestedVarParamGiven(var P: TR);

  procedure Inner;
  begin
    P := MakeR(6);
    Note('in' + IntToStr(P.V));
  end;

begin
  Note('start' + IntToStr(P.V));
  Inner;
  Note('end' + IntToStr(P.V));
end;

procedure NestedParams(A: TR; B: TR; C: TR);

  procedure Inner;
  begin
    Note('inner' + IntToStr(C.V) + ',' + IntToStr(A.V));
  end;

begin
  Note('start' + IntToStr(A.V) + ',' + IntToStr(B.V) + ',' + IntToStr(C.V));
  Inner;
  Note('end');
end;

procedure NestedMixed(A: TR; B: TR);
var
  L: TR;
  M: TR;

  procedure Inner;
  begin
    Note('inner' + IntToStr(M.V) + ',' + IntToStr(B.V));
    B.V := B.V + 1;
    M.V := M.V + 1;
  end;

begin
  Note('start' + IntToStr(A.V) + ',' + IntToStr(B.V) + ',' + IntToStr(L.V) + ',' + IntToStr(M.V));
  Inner;
  Note('end' + IntToStr(B.V) + ',' + IntToStr(M.V));
end;

function NestedResultUsed: TR;

  procedure Inner;
  begin
    Note('in' + IntToStr(Result.V));
    Result.V := Result.V + 7;
  end;

begin
  Note('start' + IntToStr(Result.V));
  Inner;
  Note('end' + IntToStr(Result.V));
end;

function NestedResultGiven: TR;

  procedure Inner;
  begin
    Result := MakeR(8);
    Note('in' + IntToStr(Result.V));
  end;

begin
  Note('start' + IntToStr(Result.V));
  Inner;
  Note('end' + IntToStr(Result.V));
end;

function NestedResultAssigned: TR;
var
  M: TR;

  procedure Inner;
  begin
    Result := M;
  end;

begin
  Note('start' + IntToStr(Result.V));
  Inner;
  Note('end' + IntToStr(Result.V));
end;

function NestedNameAssigned: TR;

  procedure Inner;
  begin
    NestedNameAssigned := MakeR(3);
  end;

begin
  Note('start' + IntToStr(Result.V));
  Inner;
  Note('end' + IntToStr(Result.V));
end;

function NestedExit(N: Integer): TR;

  procedure Inner;
  begin
    Note('inner' + IntToStr(Result.V));
  end;

begin
  Note('start' + IntToStr(Result.V));
  Inner;
  if N > 0 then
    Exit(MakeR(N));
  Note('end');
end;

function NestedResultPassedOn: TR;

  procedure Inner;
  begin
    ByVal(Result);
    ByConst(Result);
    ByVar(Result);
  end;

begin
  Note('start' + IntToStr(Result.V));
  Inner;
  Note('end' + IntToStr(Result.V));
end;

procedure NestedResults;
var
  Y: TR;
begin
  Note('use');
  Y := NestedResultUsed;
  Note('used' + IntToStr(Y.V));
  Y := NestedResultGiven;
  Note('given' + IntToStr(Y.V));
  Y := NestedResultAssigned;
  Note('assigned' + IntToStr(Y.V));
  Y := NestedNameAssigned;
  Note('named' + IntToStr(Y.V));
  Y := NestedExit(5);
  Note('exit' + IntToStr(Y.V));
  Y := NestedResultPassedOn;
  Note('passed' + IntToStr(Y.V));
end;

procedure NestedHolderAndArray;
var
  H: THolder;
  A: TArr;

  procedure Inner;
  begin
    Note('in' + IntToStr(H.R.V) + ',' + IntToStr(A[0].V) + ',' + IntToStr(A[1].V));
    H.R := MakeR(9);
    A[1] := H.R;
  end;

begin
  Note('start');
  Inner;
  Note('end' + IntToStr(A[1].V));
end;

procedure NestedTwoLevels;
var
  L: TR;

  procedure Middle;
  var
    M: TR;

    procedure Innermost;
    begin
      Note('innermost' + IntToStr(L.V) + ',' + IntToStr(M.V));
      L := M;
    end;

  begin
    Note('middle');
    Innermost;
    Note('middle end');
  end;

begin
  Note('start');
  Middle;
  Note('end' + IntToStr(L.V));
end;

procedure NestedPlainBetween;
var
  A: TR;
  B: TR;
  C: TR;

  procedure Inner;
  begin
    Note('in' + IntToStr(B.V));
  end;

begin
  Note('start' + IntToStr(A.V) + ',' + IntToStr(C.V));
  Inner;
end;

procedure NestedRaising;
var
  L: TR;

  procedure Inner;
  begin
    Note('in' + IntToStr(L.V));
    raise Exception.Create('boom');
  end;

begin
  Note('start');
  Inner;
  Note('never');
end;

{ Anonymous methods. }

procedure AnonLocalRead;
var
  L: TR;
  P: TProcRef;
begin
  Note('start' + IntToStr(L.V));
  P := procedure
    begin
      Note('in' + IntToStr(L.V));
    end;
  P;
  Note('end');
end;

procedure AnonLocalAssigned;
var
  L, M: TR;
  P: TProcRef;
begin
  Note('start');
  P := procedure
    begin
      L := M;
      Note('in' + IntToStr(L.V));
    end;
  P;
  Note('end' + IntToStr(L.V));
end;

procedure AnonLocalGivenCall;
var
  L: TR;
  P: TProcRef;
begin
  Note('start');
  P := procedure
    begin
      L := MakeR(3);
      Note('in' + IntToStr(L.V));
    end;
  P;
  Note('end' + IntToStr(L.V));
end;

procedure AnonLocalGivenInOuter;
var
  L: TR;
  P: TProcRef;
begin
  Note('start');
  L := MakeR(4);
  P := procedure
    begin
      Note('in' + IntToStr(L.V));
    end;
  P;
  L := Twice(L);
  P;
  Note('end');
end;

procedure AnonLocalPassedOn;
var
  L: TR;
  P: TProcRef;
begin
  Note('start');
  P := procedure
    begin
      ByVal(L);
      ByConst(L);
      ByVar(L);
    end;
  P;
  Note('end' + IntToStr(L.V));
end;

procedure AnonParamRead(Q: TR);
var
  P: TProcRef;
begin
  Note('start' + IntToStr(Q.V));
  P := procedure
    begin
      Note('in' + IntToStr(Q.V));
    end;
  P;
  Note('end');
end;

procedure AnonParamGivenCall(Q: TR);
var
  P: TProcRef;
begin
  Note('start' + IntToStr(Q.V));
  P := procedure
    begin
      Q := MakeR(5);
      Note('in' + IntToStr(Q.V));
    end;
  P;
  Note('end' + IntToStr(Q.V));
end;

procedure AnonParamPassedOn(Q: TR);
var
  P: TProcRef;
begin
  Note('start' + IntToStr(Q.V));
  P := procedure
    begin
      ByVal(Q);
      ByConst(Q);
      ByVar(Q);
    end;
  P;
  Note('end' + IntToStr(Q.V));
end;

procedure AnonParamNotNamed(Q: TR);
begin
  Note('start');
  Kept := procedure
    begin
      Note('kept' + IntToStr(Q.V));
    end;
  Note('end');
end;

procedure AnonParamChanged(Q: TR);
var
  P: TProcRef;
begin
  Note('start');
  P := procedure
    begin
      Q.V := Q.V + 5;
      Note('in' + IntToStr(Q.V));
    end;
  P;
  Note('end');
end;

procedure AnonConstParam(const Q: TR);
var
  P: TProcRef;
begin
  Note('start' + IntToStr(Q.V));
  P := procedure
    begin
      Note('in' + IntToStr(Q.V));
    end;
  P;
  Note('end');
end;

procedure AnonTwoParams(A: TR; B: TR);
var
  L: TR;
  P: TProcRef;
begin
  Note('start');
  P := procedure
    begin
      Note('in' + IntToStr(B.V) + ',' + IntToStr(L.V) + ',' + IntToStr(A.V));
    end;
  P;
  Note('end');
end;

procedure AnonMixed(A: TR; B: TR);
var
  C: TR;
  D: TR;
  P: TProcRef;
begin
  Note('start' + IntToStr(A.V) + ',' + IntToStr(B.V) + ',' + IntToStr(C.V) + ',' + IntToStr(D.V));
  P := procedure
    begin
      Note('in' + IntToStr(D.V) + ',' + IntToStr(B.V));
      B.V := B.V + 1;
      D.V := D.V + 1;
    end;
  P;
  Note('end' + IntToStr(B.V) + ',' + IntToStr(D.V));
end;

function AnonReturned: TFuncRef;
var
  L: TR;
begin
  Note('start' + IntToStr(L.V));
  Result := function: Integer
    begin
      L.V := L.V + 1;
      Note('call' + IntToStr(L.V));
      Result := L.V;
    end;
  Note('end');
end;

procedure AnonUseReturned;
var
  F: TFuncRef;
begin
  F := AnonReturned();
  Note('got');
  Note(IntToStr(F()));
  Note(IntToStr(F()));
  F := nil;
  Note('nil');
end;

procedure AnonStoredInGlobal(Q: TR);
var
  L: TR;
begin
  Note('start' + IntToStr(L.V) + ',' + IntToStr(Q.V));
  Kept := procedure
    begin
      Note('kept' + IntToStr(L.V) + ',' + IntToStr(Q.V));
      L := Q;
    end;
  Note('end');
end;

procedure AnonCaptureOrder;
var
  A: TR;
  B: TR;
  C: TR;
  P: TProcRef;
begin
  Note('start');
  P := procedure
    begin
      Note('in' + IntToStr(B.V) + ',' + IntToStr(C.V) + ',' + IntToStr(A.V));
    end;
  P;
  Note('end' + IntToStr(A.V) + ',' + IntToStr(B.V) + ',' + IntToStr(C.V));
end;

procedure AnonTwoMethods;
var
  A: TR;
  B: TR;
  C: TR;
  P, Q: TProcRef;
begin
  Note('start');
  P := procedure
    begin
      Note('p' + IntToStr(C.V));
    end;
  Q := procedure
    begin
      Note('q' + IntToStr(A.V) + ',' + IntToStr(B.V));
    end;
  P;
  Q;
  Note('end' + IntToStr(A.V) + ',' + IntToStr(B.V) + ',' + IntToStr(C.V));
end;

procedure AnonOuterNamesFirst;
var
  A: TR;
  B: TR;
  P: TProcRef;
begin
  Note('start' + IntToStr(B.V));
  P := procedure
    begin
      Note('in' + IntToStr(A.V) + ',' + IntToStr(B.V));
    end;
  P;
  Note('end' + IntToStr(A.V) + ',' + IntToStr(B.V));
end;

procedure AnonPlainBetween;
var
  A: TR;
  B: TR;
  C: TR;
  D: TR;
  P: TProcRef;
begin
  Note('start' + IntToStr(A.V) + ',' + IntToStr(B.V) + ',' + IntToStr(C.V) + ',' + IntToStr(D.V));
  P := procedure
    begin
      Note('in' + IntToStr(B.V) + ',' + IntToStr(D.V));
    end;
  P;
end;

procedure AnonHolderAndArray;
var
  H: THolder;
  A: TArr;
  P: TProcRef;
begin
  Note('start');
  P := procedure
    begin
      Note('in' + IntToStr(H.R.V) + ',' + IntToStr(A[0].V) + ',' + IntToStr(A[1].V));
      H.R := MakeR(9);
      A[1] := H.R;
    end;
  P;
  Note('end' + IntToStr(A[1].V));
end;

procedure AnonArrayParam(A: TArr);
var
  P: TProcRef;
begin
  Note('start');
  P := procedure
    begin
      Note('in' + IntToStr(A[0].V) + ',' + IntToStr(A[1].V));
    end;
  P;
  Note('end');
end;

procedure AnonInLoop;
var
  L: TR;
  I: Integer;
  Procs: array[0..1] of TProcRef;
begin
  Note('start');
  for I := 0 to 1 do
  begin
    L := MakeR(I);
    Procs[I] := procedure
      begin
        Note('in' + IntToStr(L.V));
      end;
  end;
  Procs[0]();
  Procs[1]();
  Note('end');
end;

procedure AnonAndNested;
var
  L: TR;
  P: TProcRef;

  procedure Inner;
  begin
    Note('nested' + IntToStr(L.V));
    L := MakeR(11);
  end;

begin
  Note('start');
  P := procedure
    begin
      Note('anon' + IntToStr(L.V));
    end;
  Inner;
  P;
  Note('end');
end;

procedure AnonAndNestedParam(A: TR; B: TR);
var
  P: TProcRef;

  procedure Inner;
  begin
    Note('inner' + IntToStr(A.V));
    A.V := A.V + 1;
  end;

begin
  Note('start' + IntToStr(A.V) + ',' + IntToStr(B.V));
  P := procedure
    begin
      Note('anon' + IntToStr(A.V));
    end;
  Inner;
  P;
  Note('end' + IntToStr(A.V));
end;

procedure AnonInnerAnonymous;
var
  P: TProcRef;
begin
  Note('start');
  P := procedure
    var
      L: TR;
      Q: TProcRef;
    begin
      Note('outer anon' + IntToStr(L.V));
      Q := procedure
        begin
          Note('inner anon' + IntToStr(L.V));
        end;
      Q;
      Note('outer anon end');
    end;
  P;
  Note('end');
end;

procedure AnonParameter;
var
  P: TRProc;
begin
  Note('start');
  P := procedure(R: TR)
    var
      Q: TProcRef;
    begin
      Note('param' + IntToStr(R.V));
      Q := procedure
        begin
          Note('inner' + IntToStr(R.V));
        end;
      Q;
    end;
  P(MakeR(12));
  Note('end');
end;

procedure AnonInAnon;
var
  L: TR;
  P: TProcRef;
begin
  Note('start' + IntToStr(L.V));
  P := procedure
    var
      M: TR;
    begin
      Note('outer' + IntToStr(M.V));
      Kept := procedure
        begin
          Note('kept' + IntToStr(M.V) + ',' + IntToStr(L.V));
        end;
    end;
  P;
  Note('end');
end;

procedure AnonInNested;
var
  L: TR;

  procedure Inner;
  var
    M: TR;
  begin
    Note('inner' + IntToStr(M.V));
    Kept2 := procedure
      begin
        Note('kept2 ' + IntToStr(M.V) + ',' + IntToStr(L.V));
      end;
    Note('inner end');
  end;

begin
  Note('start' + IntToStr(L.V));
  Inner;
  Note('end');
end;

procedure AnonInline;
var
  P: TProcRef;
begin
  Note('start');
  begin
    var L: TR;
    Note('block' + IntToStr(L.V));
    P := procedure
      begin
        Note('in' + IntToStr(L.V));
      end;
  end;
  Note('after');
  P;
  Note('end');
end;

procedure AnonInlineGiven;
var
  P: TProcRef;
begin
  Note('start');
  var L: TR := MakeR(1);
  Note('declared' + IntToStr(L.V));
  P := procedure
    begin
      Note('in' + IntToStr(L.V));
    end;
  P;
  Note('end');
end;

procedure AnonInlineInLoop;
var
  I: Integer;
  Procs: array[0..1] of TProcRef;
begin
  Note('start');
  for I := 0 to 1 do
  begin
    var L: TR;
    Note('pass' + IntToStr(L.V));
    L.V := L.V + I;
    Procs[I] := procedure
      begin
        Note('in' + IntToStr(L.V));
      end;
  end;
  Procs[0]();
  Procs[1]();
  Note('end');
end;

procedure AnonWithCall;
var
  P: TProcRef;
begin
  Note('start');
  with MakeR(1) do
  begin
    Note('with' + IntToStr(V));
    P := procedure
      begin
        Note('in' + IntToStr(V));
      end;
    P;
  end;
  Note('after');
  P;
  with MakeR(2) do
    Note('second' + IntToStr(V));
  P;
  Note('end');
end;

procedure AnonWithLocal;
var
  L: TR;
  P: TProcRef;
begin
  Note('start');
  with L do
    P := procedure
      begin
        Note('in' + IntToStr(V));
      end;
  P;
  Note('end');
end;

function AnonResultAndCaptured: TR;
var
  L: TR;
  P: TProcRef;
begin
  Note('start' + IntToStr(Result.V));
  P := procedure
    begin
      L := MakeR(2);
    end;
  P;
  Result := L;
  Note('end');
end;

procedure AnonExitEarly(N: Integer);
var
  L: TR;
  P: TProcRef;
begin
  Note('start');
  P := procedure
    begin
      Note('in' + IntToStr(L.V));
    end;
  if N > 0 then
  begin
    P;
    Exit;
  end;
  Note('end');
end;

procedure AnonRaising;
var
  L: TR;
  P: TProcRef;
begin
  Note('start');
  P := procedure
    begin
      Note('in' + IntToStr(L.V));
      raise Exception.Create('boom');
    end;
  P;
  Note('never');
end;

procedure AnonRecursive(N: Integer);
var
  L: TR;
  P: TProcRef;
begin
  Note('r' + IntToStr(N));
  P := procedure
    begin
      Note('in' + IntToStr(L.V));
    end;
  if N > 0 then
    AnonRecursive(N - 1);
  P;
end;

{ Methods and a generic method. }

procedure TRunner.Run(Q: TR);
var
  L: TR;
  P: TProcRef;
begin
  Note('start' + Name + IntToStr(Q.V) + ',' + IntToStr(L.V));
  P := procedure
    begin
      Note('in' + Name + IntToStr(L.V) + ',' + IntToStr(Q.V));
      L := Q;
    end;
  P;
  Note('end' + IntToStr(L.V));
end;

procedure TRunner.Nested;
var
  L: TR;

  procedure Inner;
  begin
    Note('inner' + Name + IntToStr(L.V));
    L := MakeR(2);
  end;

begin
  Note('start');
  Inner;
  Note('end' + IntToStr(L.V));
end;

procedure TBox.Run;
var
  L: TR;

  procedure Inner;
  begin
    Note('inner' + IntToStr(N) + ',' + IntToStr(L.V));
    N := L.V;
  end;

begin
  Note('start');
  Inner;
  Note('end' + IntToStr(N));
end;

class procedure TGen.Keep<T>(const X: T);
var
  L: T;
begin
  Note('keep');
  L := X;
  Kept := procedure
    var
      M: T;
    begin
      M := L;
      Note('kept');
    end;
  Note('end');
end;

class procedure TGen.Use<T>(X: T);
var
  P: TProcRef;
begin
  Note('use');
  P := procedure
    var
      M: T;
    begin
      M := X;
      Note('anon');
    end;
  P;
  Note('end');
end;

procedure Methods;
var
  Runner: TRunner;
  B: TBox;
  G: TR;
begin
  Runner := TRunner.Create;
  try
    Runner.Name := 'r';
    Note('methods' + IntToStr(G.V));
    Show('Methods');
    Runner.Run(G);
    Show('TRunner.Run');
    Runner.Nested;
    Show('TRunner.Nested');
    B.N := 1;
    B.Run;
    Show('TBox.Run');
    TGen.Keep<TR>(G);
    Show('TGen.Keep<TR>');
    Kept;
    Show('Kept called');
    Kept := nil;
    Show('Kept released');
    TGen.Use<TR>(G);
    Show('TGen.Use<TR>');
    TGen.Keep<Integer>(5);
    Kept;
    Kept := nil;
    Show('TGen.Keep<Integer>');
  finally
    Runner.Free;
  end;
end;

var
  G: TR;
  GA: TArr;
  X: TR;

begin
  try
    Show('Globals');
    NestedLocalRead;
    Show('NestedLocalRead');
    NestedLocalAssigned;
    Show('NestedLocalAssigned');
    NestedLocalGivenCall;
    Show('NestedLocalGivenCall');
    NestedLocalGivenCallNamed;
    Show('NestedLocalGivenCallNamed');
    NestedLocalGivenInOuter;
    Show('NestedLocalGivenInOuter');
    NestedLocalPassedOn;
    Show('NestedLocalPassedOn');
    NestedParamRead(G);
    Show('NestedParamRead');
    NestedParamAssigned(G);
    Show('NestedParamAssigned');
    NestedParamGivenCall(G);
    Show('NestedParamGivenCall');
    NestedParamPassedOn(G);
    Show('NestedParamPassedOn');
    NestedConstParamRead(G);
    Show('NestedConstParamRead');
    X := G;
    Show('X := G');
    NestedVarParamGiven(X);
    Show('NestedVarParamGiven');
    NestedParams(G, MakeR(1), MakeR(2));
    Show('NestedParams');
    NestedMixed(G, MakeR(9));
    Show('NestedMixed');
    NestedResults;
    Show('NestedResults');
    X := NestedResultUsed;
    Show('X := NestedResultUsed');
    NestedHolderAndArray;
    Show('NestedHolderAndArray');
    NestedTwoLevels;
    Show('NestedTwoLevels');
    NestedPlainBetween;
    Show('NestedPlainBetween');
    try
      NestedRaising;
    except
      on E: Exception do Note(E.ClassName + ':' + E.Message);
    end;
    Show('NestedRaising');
    AnonLocalRead;
    Show('AnonLocalRead');
    AnonLocalAssigned;
    Show('AnonLocalAssigned');
    AnonLocalGivenCall;
    Show('AnonLocalGivenCall');
    AnonLocalGivenInOuter;
    Show('AnonLocalGivenInOuter');
    AnonLocalPassedOn;
    Show('AnonLocalPassedOn');
    AnonParamRead(G);
    Show('AnonParamRead');
    AnonParamGivenCall(G);
    Show('AnonParamGivenCall');
    AnonParamPassedOn(G);
    Show('AnonParamPassedOn');
    AnonParamNotNamed(G);
    Show('AnonParamNotNamed');
    Kept;
    Show('Kept called');
    Kept := nil;
    Show('Kept released');
    AnonParamChanged(G);
    Show('AnonParamChanged');
    AnonConstParam(G);
    Show('AnonConstParam');
    AnonTwoParams(G, MakeR(3));
    Show('AnonTwoParams');
    AnonMixed(G, MakeR(7));
    Show('AnonMixed');
    AnonUseReturned;
    Show('AnonUseReturned');
    AnonStoredInGlobal(G);
    Show('AnonStoredInGlobal');
    Kept;
    Show('Kept called');
    Kept := nil;
    Show('Kept released');
    AnonCaptureOrder;
    Show('AnonCaptureOrder');
    AnonTwoMethods;
    Show('AnonTwoMethods');
    AnonOuterNamesFirst;
    Show('AnonOuterNamesFirst');
    AnonPlainBetween;
    Show('AnonPlainBetween');
    AnonHolderAndArray;
    Show('AnonHolderAndArray');
    AnonArrayParam(GA);
    Show('AnonArrayParam');
    AnonInLoop;
    Show('AnonInLoop');
    AnonAndNested;
    Show('AnonAndNested');
    AnonAndNestedParam(G, MakeR(3));
    Show('AnonAndNestedParam');
    AnonInnerAnonymous;
    Show('AnonInnerAnonymous');
    AnonParameter;
    Show('AnonParameter');
    AnonInAnon;
    Show('AnonInAnon');
    Kept;
    Show('Kept called');
    Kept := nil;
    Show('Kept released');
    AnonInNested;
    Show('AnonInNested');
    Kept2;
    Show('Kept2 called');
    Kept2 := nil;
    Show('Kept2 released');
    AnonInline;
    Show('AnonInline');
    AnonInlineGiven;
    Show('AnonInlineGiven');
    AnonInlineInLoop;
    Show('AnonInlineInLoop');
    AnonWithCall;
    Show('AnonWithCall');
    AnonWithLocal;
    Show('AnonWithLocal');
    X := AnonResultAndCaptured;
    Show('X := AnonResultAndCaptured');
    AnonExitEarly(1);
    Show('AnonExitEarly');
    try
      AnonRaising;
    except
      on E: Exception do Note(E.ClassName + ':' + E.Message);
    end;
    Show('AnonRaising');
    AnonRecursive(1);
    Show('AnonRecursive');
    Methods;
    Show('Methods end');
  except
    on E: Exception do WriteLn('Exception ', E.ClassName, ': ', E.Message);
  end;
end.

(* Output:
Globals: I10 I20 I30 I40
NestedLocalRead: I50 start in50 end F50
NestedLocalAssigned: I60 I70 start A60<70 in70 end70 F70 F70
NestedLocalGivenCall: I80 start I90 MakeR3:90 A80<93 F93 in93 end93 F93
NestedLocalGivenCallNamed: I100 start I110 Twice100:110 A100<200 F200 in200 end200 F200
NestedLocalGivenInOuter: I120 start MakeR4:120 in124 end F124
NestedLocalPassedOn: I130 start I140 A140<130 ByVal130 F130 ByConst130 ByVar130 in131 end131 F131
NestedParamRead: I150 A150<10 start10 in10 end F10
NestedParamAssigned: I160 A160<10 I170 start10 A10<170 in170 end170 F170 F170
NestedParamGivenCall: I180 A180<10 start10 I190 MakeR5:190 A10<195 F195 in195 end195 F195
NestedParamPassedOn: I200 A200<10 start10 I210 A210<10 ByVal10 F10 ByConst10 ByVar10 end11 F11
NestedConstParamRead: start10 in10 I220 A220<10 ByVal10 F10 end
X := G: A40<10
NestedVarParamGiven: start10 I230 MakeR6:230 A10<236 F236 in236 end236
NestedParams: I240 I250 MakeR1:240 MakeR2:250 I260 A260<10 I270 A270<241 I280 A280<252 start10,241,252 inner252,10 end F241 F10 F252 F252 F241
NestedMixed: I290 MakeR9:290 I300 A300<10 I310 A310<299 I320 I330 start10,299,320,330 inner330,299 end300,331 F331 F320 F10 F300 F299
NestedResults: I340 use start340 in340 end347 used347 start347 I350 MakeR8:350 A347<358 F358 in358 end358 given358 I360 start358 A358<360 end360 F360 assigned360 start360 I370 MakeR3:370 A360<373 F373 end373 named373 start373 inner373 I380 MakeR5:380 A373<385 F385 exit385 start385 I390 A390<385 ByVal385 F385 ByConst385 ByVar385 end386 passed386 F386
X := NestedResultUsed: I400 start400 in400 end407 A236<407 F407
NestedHolderAndArray: I410 I420 I430 start in410,420,430 I440 MakeR9:440 A410<449 F449 A430<449 end449 F420 F449 F449
NestedTwoLevels: I450 start I460 middle innermost450,460 A450<460 middle end F460 end460 F460
NestedPlainBetween: I470 I480 I490 start470,490 in480 F490 F480 F470
NestedRaising: I500 start in500 F500 Exception:boom
AnonLocalRead: I510 start510 in510 end F510
AnonLocalAssigned: I520 I530 start A530<520 in520 end520 F520 F520
AnonLocalGivenCall: I540 start I550 MakeR3:550 A540<553 F553 in553 end553 F553
AnonLocalGivenInOuter: I560 start I570 MakeR4:570 A560<574 F574 in574 I580 Twice574:580 A574<1148 F1148 in1148 end F1148
AnonLocalPassedOn: I590 start I600 A600<590 ByVal590 F590 ByConst590 ByVar590 end591 F591
AnonParamRead: I610 A610<10 I620 A620<10 start10 in10 end F10 F10
AnonParamGivenCall: I630 A630<10 I640 A640<10 start10 I650 MakeR5:650 A10<655 F655 in655 end655 F655 F10
AnonParamPassedOn: I660 A660<10 I670 A670<10 start10 I680 A680<10 ByVal10 F10 ByConst10 ByVar10 end11 F11 F10
AnonParamNotNamed: I690 A690<10 I700 A700<10 start end F10
Kept called: kept10
Kept released: F10
AnonParamChanged: I710 A710<10 I720 A720<10 start in15 end F15 F10
AnonConstParam: I730 A730<10 start10 in10 end F10
AnonTwoParams: I740 MakeR3:740 I750 A750<10 I760 A760<743 I770 I780 I790 A770<10 A790<743 start in743,780,10 end F743 F780 F10 F743 F10 F743
AnonMixed: I800 MakeR7:800 I810 A810<10 I820 A820<807 I830 I840 I850 A840<807 start10,807,830,850 in850,807 end808,851 F830 F851 F808 F807 F10 F807
AnonUseReturned: I860 start860 end got call861 861 call862 862 F862 nil
AnonStoredInGlobal: I870 A870<10 I880 I890 A880<10 start890,10 end F10
Kept called: kept890,10 A890<10
Kept released: F10 F10
AnonCaptureOrder: I900 I910 I920 start in920,910,900 end900,920,910 F920 F910 F900
AnonTwoMethods: I930 I940 I950 start p950 q940,930 end940,930,950 F950 F940 F930
AnonOuterNamesFirst: I960 I970 start960 in970,960 end970,960 F970 F960
AnonPlainBetween: I980 I990 I1000 I1010 start980,1010,990,1000 in1010,1000 F990 F980 F1010 F1000
AnonHolderAndArray: I1020 I1030 I1040 start in1040,1020,1030 I1050 MakeR9:1050 A1040<1059 F1059 A1030<1059 end1059 F1059 F1020 F1059
AnonArrayParam: I1060 I1070 A1060<20 A1070<30 I1080 I1090 A1080<20 A1090<30 start in20,30 end F20 F30 F20 F30
AnonInLoop: I1100 start I1110 MakeR0:1110 A1100<1110 F1110 I1120 MakeR1:1120 A1110<1121 F1121 in1121 in1121 end F1121
AnonAndNested: I1130 start nested1130 I1140 MakeR11:1140 A1130<1151 F1151 anon1151 end F1151
AnonAndNestedParam: I1150 MakeR3:1150 I1160 A1160<10 I1170 A1170<1153 I1180 A1180<10 start10,1153 inner10 anon11 end11 F11 F1153 F10 F1153
AnonInnerAnonymous: start I1190 outer anon1190 inner anon1190 outer anon end F1190 end
AnonParameter: start I1200 MakeR12:1200 I1210 A1210<1212 I1220 A1220<1212 param1212 inner1212 F1212 F1212 F1212 end
AnonInAnon: I1230 start1230 I1240 outer1240 end
Kept called: kept1240,1230
Kept released: F1230 F1240
AnonInNested: I1250 start1250 I1260 inner1260 inner end end
Kept2 called: kept2 1260,1250
Kept2 released: F1250 F1260
AnonInline: I1270 start block1270 after in1270 end F1270
AnonInlineGiven: I1280 start I1290 MakeR1:1290 A1280<1291 F1291 declared1291 in1291 end F1291
AnonInlineInLoop: I1300 start pass1300 pass1300 in1301 in1301 end F1301
AnonWithCall: start I1310 MakeR1:1310 with1311 in1311 F1311 after in1311 I1320 MakeR2:1320 second1322 F1322 in1311 end
AnonWithLocal: I1330 start in1330 end F1330
X := AnonResultAndCaptured: I1340 I1350 start1340 I1360 MakeR2:1360 A1350<1362 F1362 A1340<1362 end F1362 A407<1362 F1362
AnonExitEarly: I1370 start in1370 F1370
AnonRaising: I1380 start in1380 F1380 Exception:boom
AnonRecursive: I1390 r1 I1400 r0 in1400 F1400 in1390 F1390
Methods: I1410 methods1410
TRunner.Run: I1420 A1420<1410 I1430 I1440 A1430<1410 startr1410,1440 inr1440,1410 A1440<1410 end1410 F1410 F1410 F1410
TRunner.Nested: I1450 start innerr1450 I1460 MakeR2:1460 A1450<1462 F1462 end1462 F1462
TBox.Run: I1470 start inner1,1470 end1470 F1470
TGen.Keep<TR>: I1480 keep A1480<1410 end
Kept called: I1490 A1490<1410 kept F1410
Kept released: F1410
TGen.Use<TR>: I1500 A1500<1410 I1510 A1510<1410 use I1520 A1520<1410 anon F1410 end F1410 F1410
TGen.Keep<Integer>: keep end kept
Methods end: F1410
*)
