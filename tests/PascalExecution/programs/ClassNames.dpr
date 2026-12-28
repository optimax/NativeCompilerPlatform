program ClassNames;
{ The names of nested and generic types (TO-DO-PAS "Native Pascal: Class Names of Nested and Generic Classes"), as dcc64
  37.0 gives them: ClassName, UnitName and QualifiedClassName; TypeInfo's name; TRttiType's Name, and its QualifiedName
  for a type of a unit's interface (dcc64's RTTI raises ENonPublicType for another's); a nested component class as
  WriteComponent and a TWriter of qualified names stream it, as RegisterClass and GetClass take it, and as ReadComponent
  makes it again. Written for these checks. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils, System.Classes, System.TypInfo, System.Rtti, System.Generics.Collections, ClassNamesTypes;

type
  TLocal = class
  public type
    TDeep = class
    end;
  end;
  TLocalBox<T> = class
  end;

procedure Show(C: TClass);
begin
  Writeln(C.ClassName, ' | ', C.UnitName, ' | ', C.QualifiedClassName);
end;

procedure ShowInfo(Info: PTypeInfo; Qualified: Boolean);
var
  Context: TRttiContext;
  RttiType: TRttiType;
begin
  RttiType := Context.GetType(Info);
  if Qualified then
    Writeln(string(Info^.Name), ' | ', RttiType.Name, ' | ', RttiType.QualifiedName)
  else
    Writeln(string(Info^.Name), ' | ', RttiType.Name);
end;

{ The class name a stream holds after its signature: a length byte and its UTF-8 bytes. }
function StreamedClassName(Stream: TMemoryStream): string;
var
  Bytes: PByte;
  Name: UTF8String;
begin
  Bytes := PByte(Stream.Memory);
  SetString(Name, PAnsiChar(@Bytes[5]), Bytes[4]);
  Result := string(Name);
end;

procedure ShowStreaming;
var
  Part: TComponent;
  Copy: TComponent;
  Stream: TMemoryStream;
  Writer: TWriter;
begin
  Part := TOuter.TPart.Create(nil);
  Stream := TMemoryStream.Create;
  try
    Part.Name := 'Part1';
    Stream.WriteComponent(Part);
    Writeln('streamed: ', StreamedClassName(Stream));
    RegisterClass(TOuter.TPart);
    Writeln('GetClass: ', GetClass('TOuter.TPart') = TOuter.TPart, ' ', GetClass('TPart') = nil);
    Stream.Position := 0;
    Copy := Stream.ReadComponent(nil);
    Writeln('read: ', Copy.ClassName, ' ', Copy.Name);
    Copy.Free;
    Stream.Clear;
    Writer := TWriter.Create(Stream, 4096);
    try
      Writer.UseQualifiedNames := True;
      Writer.WriteRootComponent(Part);
    finally
      Writer.Free;
    end;
    Writeln('qualified: ', StreamedClassName(Stream));
  finally
    Stream.Free;
    Part.Free;
  end;
end;

begin
  Show(TOuter.TInner);
  Show(TOuter.TBox<Integer>);
  Show(TBox<Integer>);
  Show(TBox<string>);
  Show(TBox<TOuter>);
  Show(TBox<TOuter.TInner>);
  Show(TBox<TBox<Byte>>);
  Show(TBox<TMyInt>);
  Show(TPair2<string, TObject>);
  Show(TList<Integer>);
  Show(TDictionary<string, TObject>);
  Show(TBox<TOuter.TPoint>);
  Show(TBox<TRecordBox<Char>>);
  Show(TLocal.TDeep);
  Show(TLocalBox<TLocal>);
  Show(TBox<TLocal.TDeep>);
  Show(TGenOuter<Integer>.TNested);
  Show(TBox<TArray<Integer>>);
  Show(TBox<TBytes>);
  Show(TBox<PInteger>);
  Show(TBox<Pointer>);
  Show(TBox<TClass>);
  Show(TObject);
  Show(Exception);
  Writeln(string(PTypeInfo(TypeInfo(TLocal.TDeep))^.Name));
  Writeln(string(PTypeInfo(TypeInfo(TLocalBox<Integer>))^.Name));
  ShowInfo(TypeInfo(TOuter.TInner), True);
  ShowInfo(TypeInfo(TOuter.TPoint), True);
  ShowInfo(TypeInfo(TBox<Integer>), False);
  ShowInfo(TypeInfo(TRecordBox<Double>), False);
  ShowInfo(TypeInfo(TOuter.TBox<string>), False);
  ShowInfo(TypeInfo(TPair2<TOuter.TInner, Boolean>), False);
  ShowInfo(TypeInfo(TOuter), True);
  ShowInfo(TypeInfo(TList<string>), False);
  ShowStreaming;
end.

(* Output:
TOuter.TInner | ClassNamesTypes | ClassNamesTypes.TOuter.TInner
TOuter.TBox<System.Integer> | ClassNamesTypes | ClassNamesTypes.TOuter.TBox<System.Integer>
TBox<System.Integer> | ClassNamesTypes | ClassNamesTypes.TBox<System.Integer>
TBox<System.string> | ClassNamesTypes | ClassNamesTypes.TBox<System.string>
TBox<ClassNamesTypes.TOuter> | ClassNamesTypes | ClassNamesTypes.TBox<ClassNamesTypes.TOuter>
TBox<ClassNamesTypes.TOuter.TInner> | ClassNamesTypes | ClassNamesTypes.TBox<ClassNamesTypes.TOuter.TInner>
TBox<ClassNamesTypes.TBox<System.Byte>> | ClassNamesTypes | ClassNamesTypes.TBox<ClassNamesTypes.TBox<System.Byte>>
TBox<System.Integer> | ClassNamesTypes | ClassNamesTypes.TBox<System.Integer>
TPair2<System.string,System.TObject> | ClassNamesTypes | ClassNamesTypes.TPair2<System.string,System.TObject>
TList<System.Integer> | System.Generics.Collections | System.Generics.Collections.TList<System.Integer>
TDictionary<System.string,System.TObject> | System.Generics.Collections | System.Generics.Collections.TDictionary<System.string,System.TObject>
TBox<ClassNamesTypes.TOuter.TPoint> | ClassNamesTypes | ClassNamesTypes.TBox<ClassNamesTypes.TOuter.TPoint>
TBox<ClassNamesTypes.TRecordBox<System.Char>> | ClassNamesTypes | ClassNamesTypes.TBox<ClassNamesTypes.TRecordBox<System.Char>>
TLocal.TDeep | ClassNames | ClassNames.TLocal.TDeep
TLocalBox<ClassNames.TLocal> | ClassNames | ClassNames.TLocalBox<ClassNames.TLocal>
TBox<ClassNames.TLocal.TDeep> | ClassNamesTypes | ClassNamesTypes.TBox<ClassNames.TLocal.TDeep>
TGenOuter<System.Integer>.TNested | ClassNamesTypes | ClassNamesTypes.TGenOuter<System.Integer>.TNested
TBox<System.TArray<System.Integer>> | ClassNamesTypes | ClassNamesTypes.TBox<System.TArray<System.Integer>>
TBox<System.TArray<System.Byte>> | ClassNamesTypes | ClassNamesTypes.TBox<System.TArray<System.Byte>>
TBox<System.PInteger> | ClassNamesTypes | ClassNamesTypes.TBox<System.PInteger>
TBox<System.Pointer> | ClassNamesTypes | ClassNamesTypes.TBox<System.Pointer>
TBox<System.TClass> | ClassNamesTypes | ClassNamesTypes.TBox<System.TClass>
TObject | System | System.TObject
Exception | System.SysUtils | System.SysUtils.Exception
TLocal.TDeep
TLocalBox<System.Integer>
TOuter.TInner | TOuter.TInner | ClassNamesTypes.TOuter.TInner
TOuter.TPoint | TOuter.TPoint | ClassNamesTypes.TOuter.TPoint
TBox<System.Integer> | TBox<System.Integer>
TRecordBox<System.Double> | TRecordBox<System.Double>
TOuter.TBox<System.string> | TOuter.TBox<System.string>
TPair2<ClassNamesTypes.TOuter.TInner,System.Boolean> | TPair2<ClassNamesTypes.TOuter.TInner,System.Boolean>
TOuter | TOuter | ClassNamesTypes.TOuter
TList<System.string> | TList<System.string>
streamed: TOuter.TPart
GetClass: TRUE TRUE
read: TOuter.TPart Part1
qualified: ClassNamesTypes.TOuter.TPart
*)
