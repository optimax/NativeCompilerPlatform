program CleanupInstanceNilFields;
{ The fields CleanupInstance ends read as nil after it, as dcc64 37.0 leaves them (TO-DO-PAS "Native Pascal:
  CleanupInstance's Fields Read as nil, as dcc64"): in an override of FreeInstance, a string, an AnsiString, a WideString,
  an interface, a dynamic array, a record's string and interface, a static array's strings and a static array of records'
  strings read empty and nil after CleanupInstance, the interface's object destroyed by it, and the fields it does not end
  (an Integer, a record's Integer) keep their values. The output is dcc64's. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils;

type
  IThing = interface
    procedure Hello;
  end;

  TThing = class(TInterfacedObject, IThing)
    destructor Destroy; override;
    procedure Hello;
  end;

  TRec = record
    S: string;
    I: IThing;
    N: Integer;
  end;

  TFoo = class
    S: string;
    AS1: AnsiString;
    W: WideString;
    I: IThing;
    A: TArray<Integer>;
    AA: TArray<string>;
    R: TRec;
    SA: array[1..2] of string;
    RA: array[0..1] of TRec;
    N: Integer;
    procedure FreeInstance; override;
  end;

destructor TThing.Destroy;
begin
  WriteLn('  TThing destroyed');
  inherited;
end;

procedure TThing.Hello;
begin
  WriteLn('  hello');
end;

procedure TFoo.FreeInstance;
begin
  WriteLn('FreeInstance');
  CleanupInstance;
  WriteLn('S=[', S, '] Length ', Length(S), ' nil ', Pointer(S) = nil);
  WriteLn('AS1=[', AS1, '] nil ', Pointer(AS1) = nil);
  WriteLn('W=[', W, '] nil ', Pointer(W) = nil);
  WriteLn('I nil ', I = nil, ' ', Pointer(I) = nil);
  WriteLn('A Length ', Length(A), ' nil ', Pointer(A) = nil);
  WriteLn('AA Length ', Length(AA), ' nil ', Pointer(AA) = nil);
  WriteLn('R.S=[', R.S, '] nil ', Pointer(R.S) = nil, ' R.I nil ', R.I = nil, ' R.N ', R.N);
  WriteLn('SA=[', SA[1], '][', SA[2], '] nil ', Pointer(SA[1]) = nil, ' ', Pointer(SA[2]) = nil);
  WriteLn('RA=[', RA[0].S, '][', RA[1].S, '] nil ', Pointer(RA[0].S) = nil, ' ', Pointer(RA[1].S) = nil, ' RA[1].N ',
    RA[1].N);
  WriteLn('N ', N);
  inherited FreeInstance;
  WriteLn('freed');
end;

var
  F: TFoo;
begin
  try
    F := TFoo.Create;
    F.S := 'abc' + IntToStr(F.N + 1);
    F.AS1 := AnsiString('ansi' + IntToStr(F.N + 2));
    F.W := 'wide';
    F.I := TThing.Create;
    SetLength(F.A, 3);
    F.AA := ['x' + IntToStr(1), 'y'];
    F.R.S := 'rs' + IntToStr(2);
    F.R.I := TThing.Create;
    F.R.N := 7;
    F.SA[1] := 'one' + IntToStr(1);
    F.SA[2] := 'two' + IntToStr(2);
    F.RA[0].S := 'ra' + IntToStr(0);
    F.RA[1].S := 'ra' + IntToStr(1);
    F.RA[1].N := 9;
    F.N := 42;
    F.Free;
    WriteLn('end');
  except
    on E: Exception do
      WriteLn(E.ClassName, ': ', E.Message);
  end;
end.

(* Output:
FreeInstance
  TThing destroyed
  TThing destroyed
S=[] Length 0 nil TRUE
AS1=[] nil TRUE
W=[] nil TRUE
I nil TRUE TRUE
A Length 0 nil TRUE
AA Length 0 nil TRUE
R.S=[] nil TRUE R.I nil TRUE R.N 7
SA=[][] nil TRUE TRUE
RA=[][] nil TRUE TRUE RA[1].N 9
N 42
freed
end
*)
