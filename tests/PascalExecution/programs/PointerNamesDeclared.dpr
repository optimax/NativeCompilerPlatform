program PointerNamesDeclared;
{ A program that declares PObject and PFileRec itself, which dcc64 37.0's System does not declare (TO-DO-PAS "Native
  Pascal: System's PObject and PFileRec Beside dcc64's System"), beside System.Generics.Collections' PObject, a text
  file, a typed file, a [Weak] reference, a TObjectDictionary that frees its keys and values, an equality comparer of
  objects and TInterlocked.CompareExchange of an object, which the run-time library writes with its own _PObject and
  _PFileRec. Its output is dcc64's, the same at -O0 and -O2. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils, System.Generics.Collections, System.Generics.Defaults, System.SyncObjs;

type
  PObject = ^Integer;
  PFileRec = ^Byte;

  TNoisy = class
    Name: string;
    constructor Create(const AName: string);
    destructor Destroy; override;
  end;

  IThing = interface
    function Name: string;
  end;

  TThing = class(TInterfacedObject, IThing)
    function Name: string;
  end;

constructor TNoisy.Create(const AName: string);
begin
  Name := AName;
end;

destructor TNoisy.Destroy;
begin
  WriteLn('freed ', Name);
  inherited;
end;

function TThing.Name: string;
begin
  Result := 'thing';
end;

var
  I: Integer;
  B: Byte;
  P: PObject;
  Q: PFileRec;
  O: TObject;
  CP: System.Generics.Collections.PObject;
  T: Text;
  F: file of Integer;
  N: Integer;
  S: string;
  D: TObjectDictionary<TNoisy, TNoisy>;
  C: IEqualityComparer<TObject>;
  Target, Old: TNoisy;
  Strong: IThing;
  [Weak] Weak: IThing;
  Path: string;
begin
  I := 7;
  B := 8;
  P := @I;
  Q := @B;
  WriteLn(P^, ' ', Q^, ' ', SizeOf(P^), ' ', SizeOf(Q^));
  O := TNoisy.Create('o');
  CP := @O;
  WriteLn(TNoisy(CP^).Name, ' ', SizeOf(CP^));
  CP^.Free;
  Path := ChangeFileExt(ParamStr(0), '.tmp');
  AssignFile(T, Path);
  Rewrite(T);
  WriteLn(T, 'line one');
  CloseFile(T);
  Reset(T);
  ReadLn(T, S);
  CloseFile(T);
  WriteLn(S);
  AssignFile(F, Path);
  Rewrite(F);
  N := 42;
  Write(F, N);
  Reset(F);
  Read(F, N);
  WriteLn(N, ' ', FileSize(F));
  CloseFile(F);
  Erase(F);
  D := TObjectDictionary<TNoisy, TNoisy>.Create([doOwnsKeys, doOwnsValues]);
  D.Add(TNoisy.Create('key'), TNoisy.Create('value'));
  D.Free;
  C := TEqualityComparer<TObject>.Default;
  O := TObject.Create;
  WriteLn(C.Equals(O, O), ' ', C.Equals(O, nil), ' ', C.Equals(nil, nil));
  O.Free;
  Target := TNoisy.Create('first');
  Old := TInterlocked.CompareExchange<TNoisy>(Target, TNoisy.Create('second'), Target);
  WriteLn(Old.Name, ' ', Target.Name);
  Old.Free;
  Target.Free;
  Strong := TThing.Create;
  Weak := Strong;
  WriteLn(Weak <> nil, ' ', Weak.Name);
  Strong := nil;
  WriteLn(Weak = nil);
end.

(* Output:
7 8 4 1
o 8
freed o
line one
42 1
freed key
freed value
TRUE FALSE TRUE
first second
freed first
freed second
TRUE thing
TRUE
*)
