program InterfaceSizes;
{ The sizes of records, arrays and variants holding interfaces (TO-DO-PAS "Native Pascal: The Sizes of Records and
  Variants Holding Interfaces"): SizeOf is where the values are in memory (an array's elements SizeOf apart, a record's
  fields within SizeOf), so that a record of a string, interfaces, an array of interfaces and a Variant is made in
  GetMem's memory of SizeOf bytes, initialized, moved whole to another such block and its source cleared by FillChar,
  then finalized and freed, its interfaces released once each; a COM interface too. As dcc64 37.0 runs it, whose sizes
  are smaller (an interface 8 bytes, Native Pascal's other than a COM one's 16). Written for these checks. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils;

type
  TNoisy = class(TInterfacedObject)
  private
    FName: string;
  public
    constructor Create(const AName: string);
    destructor Destroy; override;
  end;

  IComThing = interface(IUnknown)
    ['{6B0C2A52-3D0E-4C55-9E2B-0F6C8F0A1B21}']
    procedure Touch; stdcall;
  end;

  TItem = record
    Name: string;
    Thing: IInterface;
    Count: Integer;
    Value: Variant;
    Things: array[0..1] of IInterface;
    Last: Byte;
  end;
  PItem = ^TItem;

  TComRec = record
    Com: IComThing;
    N: Integer;
  end;

constructor TNoisy.Create(const AName: string);
begin
  inherited Create;
  FName := AName;
end;

destructor TNoisy.Destroy;
begin
  Writeln('destroyed ', FName);
  inherited;
end;

procedure Strides;
var
  Items: array[0..1] of TItem;
  Variants: array[0..2] of Variant;
  Interfaces: array[0..2] of IInterface;
  Coms: array[0..1] of TComRec;
  Data: array[0..1] of TVarData;
begin
  Writeln(SizeOf(TItem) = NativeInt(@Items[1]) - NativeInt(@Items[0]), ' ',
    NativeInt(@Items[0].Last) - NativeInt(@Items[0]) < SizeOf(TItem), ' ',
    NativeInt(@Items[0].Things[1]) - NativeInt(@Items[0]) + SizeOf(IInterface) <= SizeOf(TItem), ' ',
    NativeInt(@Items[0].Value) - NativeInt(@Items[0]) + SizeOf(Variant) <= SizeOf(TItem));
  Writeln(SizeOf(Variant) = NativeInt(@Variants[1]) - NativeInt(@Variants[0]), ' ',
    SizeOf(Variant) = SizeOf(TVarData), ' ', SizeOf(TVarData) = NativeInt(@Data[1]) - NativeInt(@Data[0]));
  Writeln(SizeOf(IInterface) = NativeInt(@Interfaces[1]) - NativeInt(@Interfaces[0]), ' ',
    SizeOf(Interfaces) = 3 * SizeOf(IInterface));
  Writeln(SizeOf(TComRec) = NativeInt(@Coms[1]) - NativeInt(@Coms[0]), ' ', SizeOf(IComThing) = SizeOf(Pointer), ' ',
    NativeInt(@Coms[0].N) - NativeInt(@Coms[0]) = SizeOf(Pointer));
end;

procedure RawItems;
var
  P, Q: PItem;
begin
  GetMem(P, SizeOf(TItem));
  Initialize(P^);
  P^.Name := 'first';
  P^.Thing := TNoisy.Create('thing');
  P^.Count := 3;
  P^.Value := 'text';
  P^.Things[1] := TNoisy.Create('second');
  P^.Last := 7;
  GetMem(Q, SizeOf(TItem));
  Move(P^, Q^, SizeOf(TItem));
  FillChar(P^, SizeOf(TItem), 0);
  Writeln(Q^.Name, ' ', Q^.Count, ' ', Q^.Value, ' ', Q^.Thing <> nil, ' ', Q^.Things[0] = nil, ' ',
    Q^.Things[1] <> nil, ' ', Q^.Last);
  Writeln(P^.Name = '', ' ', P^.Thing = nil, ' ', P^.Things[1] = nil, ' ', P^.Last);
  Finalize(P^);
  FreeMem(P);
  Writeln('finalizing');
  Finalize(Q^);
  FreeMem(Q);
  Writeln('freed');
end;

procedure Cleared;
var
  P: PItem;
begin
  GetMem(P, SizeOf(TItem));
  FillChar(P^, SizeOf(TItem), 0);
  P^.Things[0] := TNoisy.Create('cleared');
  P^.Value := 42;
  Writeln(P^.Value, ' ', P^.Things[0] <> nil);
  Finalize(P^);
  FreeMem(P);
end;

begin
  Strides;
  RawItems;
  Cleared;
  Writeln('end');
end.

(* Output:
TRUE TRUE TRUE TRUE
TRUE TRUE TRUE
TRUE TRUE
TRUE TRUE TRUE
first 3 text TRUE TRUE TRUE 7
TRUE TRUE TRUE 0
finalizing
destroyed second
destroyed thing
freed
42 TRUE
destroyed cleared
end
*)
