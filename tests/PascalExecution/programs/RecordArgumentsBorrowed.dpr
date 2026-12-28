program RecordArgumentsBorrowed;
{ A record or a static array holding an interface given to a value parameter, as dcc64 37.0 counts it, which npas did not
  until TO-DO-PAS "Native Pascal: A Value Record or Static Array Argument Counted Once More by the Caller": passed by
  reference, uncounted for the call, from a global, a local (its address taken or not), an object's field, a var or const
  parameter, a pointer's target and a dynamic array's element, to a routine called directly or through a procedural
  variable, which copies it at its start where it names it, so that clearing the global inside it frees nothing before it
  ends; npas's caller copied it, counted, from a global, an addressed local, a field, an element, and any static array.
  Written for these checks. }

{$APPTYPE CONSOLE}

uses
  SysUtils;

type
  TCounter = class(TObject, IInterface)
    FName: string;
    FCount: Integer;
    constructor Create(const AName: string);
    function QueryInterface(const IID: TGUID; out Obj): HResult; stdcall;
    function _AddRef: Integer; stdcall;
    function _Release: Integer; stdcall;
  end;

  TRec = record
    I: IInterface;
    N: Integer;
  end;

  TArr = array[0..1] of IInterface;

  THolder = class
    R: TRec;
    A: TArr;
  end;

constructor TCounter.Create(const AName: string);
begin
  FName := AName;
end;

function TCounter.QueryInterface(const IID: TGUID; out Obj): HResult;
begin
  Result := E_NOINTERFACE;
end;

function TCounter._AddRef: Integer;
begin
  Inc(FCount);
  Writeln('  addref ', FName, ' ', FCount);
  Result := FCount;
end;

function TCounter._Release: Integer;
begin
  Dec(FCount);
  Writeln('  release ', FName, ' ', FCount);
  Result := FCount;
end;

procedure Ignores(R: TRec);
begin
  Writeln(' ignores');
end;

procedure Names(R: TRec);
begin
  Writeln(' names ', R.N);
end;

procedure IgnoresArray(A: TArr);
begin
  Writeln(' ignores array');
end;

procedure NamesArray(A: TArr);
begin
  Writeln(' names array ', A[0] <> nil);
end;

var
  G: TRec;
  GA: TArr;

procedure Clobbers(R: TRec);
begin
  Writeln(' clobbers');
  G.I := nil;
  Writeln(' after clear ', R.N);
end;

procedure ClobbersArray(A: TArr);
begin
  Writeln(' clobbers array');
  GA[0] := nil;
  Writeln(' after clear ', A[0] <> nil);
end;

procedure FromVar(var R: TRec; const C: TRec; var A: TArr);
begin
  Writeln('from var');
  Ignores(R);
  Names(R);
  Writeln('from const');
  Ignores(C);
  Names(C);
  Writeln('from var array');
  IgnoresArray(A);
  NamesArray(A);
end;

procedure Locals;
var
  L, M: TRec;
  LA: TArr;
  P: ^TRec;
begin
  L.I := TCounter.Create('l');
  M.I := TCounter.Create('m');
  LA[0] := TCounter.Create('la');
  P := @M;
  Writeln('local');
  Ignores(L);
  Names(L);
  Writeln('local addressed');
  Ignores(M);
  Names(M);
  Writeln('local array');
  IgnoresArray(LA);
  NamesArray(LA);
  Writeln('end of locals');
end;

type
  PRec = ^TRec;
  TRecs = array of TRec;
  TNamesProc = procedure(R: TRec);

var
  P: PRec;
  D: TRecs;
  NP: TNamesProc;
  H: THolder;
begin
  G.I := TCounter.Create('g');
  GA[0] := TCounter.Create('ga');
  Writeln('global');
  Ignores(G);
  Names(G);
  Writeln('global array');
  IgnoresArray(GA);
  NamesArray(GA);
  Locals;
  H := THolder.Create;
  H.R.I := TCounter.Create('h');
  H.A[0] := TCounter.Create('ha');
  Writeln('field');
  Ignores(H.R);
  Names(H.R);
  Writeln('field array');
  IgnoresArray(H.A);
  NamesArray(H.A);
  H.Free;
  FromVar(G, G, GA);
  New(P);
  P^.I := TCounter.Create('p');
  Writeln('pointer');
  Ignores(P^);
  Names(P^);
  Dispose(P);
  SetLength(D, 1);
  D[0].I := TCounter.Create('d');
  Writeln('element');
  Ignores(D[0]);
  Names(D[0]);
  D := nil;
  NP := Names;
  G.I := TCounter.Create('g2');
  Writeln('procedural');
  NP(G);
  Writeln('clobbers');
  Clobbers(G);
  GA[0] := TCounter.Create('ga2');
  ClobbersArray(GA);
  Writeln('end');
end.

(* Output:
  addref g 1
  addref ga 1
global
 ignores
  addref g 2
 names 0
  release g 1
global array
 ignores array
  addref ga 2
 names array TRUE
  release ga 1
  addref l 1
  addref m 1
  addref la 1
local
 ignores
  addref l 2
 names 0
  release l 1
local addressed
 ignores
  addref m 2
 names 0
  release m 1
local array
 ignores array
  addref la 2
 names array TRUE
  release la 1
end of locals
  release la 0
  release m 0
  release l 0
  addref h 1
  addref ha 1
field
 ignores
  addref h 2
 names 0
  release h 1
field array
 ignores array
  addref ha 2
 names array TRUE
  release ha 1
  release ha 0
  release h 0
from var
 ignores
  addref g 2
 names 0
  release g 1
from const
 ignores
  addref g 2
 names 0
  release g 1
from var array
 ignores array
  addref ga 2
 names array TRUE
  release ga 1
  addref p 1
pointer
 ignores
  addref p 2
 names 0
  release p 1
  release p 0
  addref d 1
element
 ignores
  addref d 2
 names 0
  release d 1
  release d 0
  addref g2 1
  release g 0
procedural
  addref g2 2
 names 0
  release g2 1
clobbers
  addref g2 2
 clobbers
  release g2 1
 after clear 0
  release g2 0
  addref ga2 1
  release ga 0
  addref ga2 2
 clobbers array
  release ga2 1
 after clear TRUE
  release ga2 0
end
*)
