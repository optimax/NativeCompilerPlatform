program NewDispose;

{ New and Dispose, Initialize and Finalize (TO-DO-PAS "Native Pascal: New and Dispose"): New gives a pointer memory of
  the heap with its value's managed parts initialized (strings empty, interfaces, dynamic arrays, variants and anonymous
  methods nil, managed records' Initialize called), Dispose finalizes them (each interface and captured variable
  released, managed records' Finalize called) and frees it; Initialize and Finalize of a variable, of an array's element
  and of memory of GetMem do their part alone; Dispose of an untyped pointer frees it. Releases are seen by objects that
  say when they are destroyed. Its output is dcc64's. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils, System.Variants;

type
  TTracked = class(TInterfacedObject)
  private
    FName: string;
  public
    constructor Create(const AName: string);
    destructor Destroy; override;
  end;

  TManaged = record
    Tag: Integer;
    class operator Initialize(out Dest: TManaged);
    class operator Finalize(var Dest: TManaged);
  end;

  TInner = record
    S: string;
    I: IInterface;
  end;

  PItem = ^TItem;
  TItem = record
    Id: Integer;
    Name: string;
    Intf: IInterface;
    Values: TArray<Integer>;
    Names: array[0..2] of string;
    V: Variant;
    Inner: TInner;
    M: TManaged;
    Proc: TProc;
    Last: IInterface;
  end;

  { Without an interface or a variant, whose sizes in memory are not Delphi's (TO-DO-PAS "Native Pascal: The Sizes of
    Records and Variants Holding Interfaces"), for memory of GetMem of its SizeOf. }
  PRawItem = ^TRawItem;
  TRawItem = record
    Id: Integer;
    Name: string;
    Values: TArray<Integer>;
    Names: array[0..1] of string;
    M: TManaged;
    Proc: TProc;
  end;

  PManaged = ^TManaged;
  PString = ^string;
  PInterface = ^IInterface;
  PCount = ^Integer;

constructor TTracked.Create(const AName: string);
begin
  inherited Create;
  FName := AName;
end;

destructor TTracked.Destroy;
begin
  Writeln('  ', FName, ' destroyed');
  inherited;
end;

class operator TManaged.Initialize(out Dest: TManaged);
begin
  Dest.Tag := 7;
  Writeln('  managed initialized');
end;

class operator TManaged.Finalize(var Dest: TManaged);
begin
  Writeln('  managed finalized, tag ', Dest.Tag);
end;

function Captured(const Name: string): TProc;
var
  Held: IInterface;
begin
  Held := TTracked.Create(Name);
  Result := procedure begin if Held <> nil then Write('') end;
end;

procedure Fill(P: PItem; const Prefix: string);
begin
  P^.Id := 1;
  P^.Name := Prefix + 'name';
  P^.Intf := TTracked.Create(Prefix + 'intf');
  P^.Values := [1, 2, 3];
  P^.Names[1] := Prefix + 'second';
  P^.V := 42;
  P^.Inner.S := Prefix + 'inner';
  P^.Inner.I := TTracked.Create(Prefix + 'inner');
  P^.M.Tag := 9;
  P^.Proc := Captured(Prefix + 'captured');
  P^.Last := TTracked.Create(Prefix + 'last');
end;

{ In a routine of its own, whose temporaries end with it in both compilers (Delphi keeps a function's result until its
  routine ends). }
procedure FillRaw(P: PRawItem);
begin
  P^.Name := 'raw name';
  P^.Values := [4, 5];
  P^.Names[1] := 'raw second';
  P^.Proc := Captured('raw captured');
end;

procedure Show(P: PItem);
begin
  Writeln('  name [', P^.Name, '] intf ', P^.Intf = nil, ' values ', Length(P^.Values), ' names [', P^.Names[0], P^.Names[1],
    P^.Names[2], '] variant empty ', VarIsEmpty(P^.V), ' inner [', P^.Inner.S, '] ', P^.Inner.I = nil, ' tag ', P^.M.Tag,
    ' proc ', Assigned(P^.Proc), ' last ', P^.Last = nil);
end;

function MadeItem: PItem;
begin
  New(Result);
  Fill(Result, 'made ');
end;

procedure Variables;
var
  R: TItem;
  A: TArray<TItem>;
begin
  Writeln('Finalize of a variable');
  Fill(@R, 'var ');
  Finalize(R);
  Writeln(' finalized');
  Show(@R);
  Writeln('Initialize of a variable');
  Initialize(R);
  Show(@R);
  Writeln('Finalize of an element');
  SetLength(A, 2);
  Fill(@A[1], 'element ');
  Finalize(A[1]);
  Show(@A[1]);
  Writeln('the routine ends');
end;

var
  P: PItem;
  RawItem: PRawItem;
  Raw: Pointer;
  PS: PString;
  PI: PInterface;
  PM: PManaged;
  PC: PCount;
begin
  Writeln('New');
  New(P);
  Show(P);
  Fill(P, 'new ');
  Show(P);
  Writeln('Dispose');
  Dispose(P);
  Writeln('a function''s result');
  Raw := MadeItem;
  Writeln('Dispose of a typecast');
  Dispose(PItem(Raw));
  Variables;
  Writeln('GetMem, Initialize, Finalize, FreeMem');
  GetMem(RawItem, SizeOf(TRawItem));
  Initialize(RawItem^);
  FillRaw(RawItem);
  Writeln('  ', RawItem^.Name, ' ', Length(RawItem^.Values), ' ', RawItem^.Names[1], ' tag ', RawItem^.M.Tag);
  Finalize(RawItem^);
  Writeln(' finalized [', RawItem^.Name, '] ', Length(RawItem^.Values), ' [', RawItem^.Names[1], '] ', Assigned(RawItem^.Proc));
  FreeMem(RawItem);
  Writeln('a string, an interface, a managed record, an integer');
  New(PS);
  PS^ := 'text ' + IntToStr(5);
  Writeln('  ', PS^);
  Dispose(PS);
  New(PI);
  PI^ := TTracked.Create('pointed');
  Dispose(PI);
  New(PM);
  Writeln('  tag ', PM^.Tag);
  Dispose(PM);
  New(PC);
  PC^ := 12;
  Writeln('  count ', PC^);
  Dispose(PC);
  GetMem(Raw, 16);
  Dispose(Raw);
  Writeln('done');
end.

(* Output:
New
  managed initialized
  name [] intf TRUE values 0 names [] variant empty TRUE inner [] TRUE tag 7 proc FALSE last TRUE
  name [new name] intf FALSE values 3 names [new second] variant empty FALSE inner [new inner] FALSE tag 9 proc TRUE last FALSE
Dispose
  new last destroyed
  new captured destroyed
  managed finalized, tag 9
  new inner destroyed
  new intf destroyed
a function's result
  managed initialized
Dispose of a typecast
  made last destroyed
  made captured destroyed
  managed finalized, tag 9
  made inner destroyed
  made intf destroyed
  managed initialized
Finalize of a variable
  var last destroyed
  var captured destroyed
  managed finalized, tag 9
  var inner destroyed
  var intf destroyed
 finalized
  name [] intf TRUE values 0 names [] variant empty TRUE inner [] TRUE tag 9 proc FALSE last TRUE
Initialize of a variable
  managed initialized
  name [] intf TRUE values 0 names [] variant empty TRUE inner [] TRUE tag 7 proc FALSE last TRUE
Finalize of an element
  managed initialized
  managed initialized
  element last destroyed
  element captured destroyed
  managed finalized, tag 9
  element inner destroyed
  element intf destroyed
  name [] intf TRUE values 0 names [] variant empty TRUE inner [] TRUE tag 9 proc FALSE last TRUE
the routine ends
  managed finalized, tag 7
  managed finalized, tag 7
  managed finalized, tag 9
GetMem, Initialize, Finalize, FreeMem
  managed initialized
  raw name 2 raw second tag 7
  raw captured destroyed
  managed finalized, tag 7
 finalized [] 0 [] FALSE
a string, an interface, a managed record, an integer
  text 5
  pointed destroyed
  managed initialized
  tag 7
  managed finalized, tag 7
  count 12
done
*)
