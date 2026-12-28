program Registry;
{ System.Win.Registry (TO-DO-PAS "Native Pascal: System.Win.Registry"), in a key of the test's own under
  HKEY_CURRENT_USER\Software (a name of its own for each run, so that runs side by side do not meet), deleted at the
  end: TRegistry's keys (OpenKey creating and not, relative and from the root, CurrentPath, CreateKey, KeyExists,
  GetKeyNames, HasSubKeys, GetKeyInfo, MoveKey, DeleteKey with its subkeys, OpenKeyReadOnly and its Access, CloseKey,
  RootKey and RootKeyName); its values of each type written and read back (strings, expandable strings, lists of
  strings, integers, Int64s, Booleans, reals, dates, Currency, bytes), GetDataType, GetDataInfo, GetDataSize,
  GetValueNames, ValueExists, DeleteValue, RenameValue; a missing value and one of another type refused, LastError;
  TRegistryIniFile's sections and values over it. The root keys and the access rights are Winapi.Windows', as in
  Delphi. }

{$APPTYPE CONSOLE}

uses
  Winapi.Windows, System.SysUtils, System.Classes, System.IOUtils, System.IniFiles, System.Win.Registry;

const
  TypeNames: array[TRegDataType] of string = ('rdUnknown', 'rdString', 'rdExpandString', 'rdInteger', 'rdBinary',
    'rdIntegerBE', 'rdLink', 'rdMultiString', 'rdInt64', 'rdNone');

var
  Base: string;

function Sorted(Strings: TStrings): string;
var
  List: TStringList;
begin
  List := TStringList.Create;
  try
    List.Assign(Strings);
    List.Sort;
    Result := List.CommaText;
  finally
    List.Free;
  end;
end;

procedure Values(Reg: TRegistry);
var
  Names: TStringList;
  Bytes: array[0..3] of Byte;
  Back: array[0..7] of Byte;
  Lines: TStringList;
  Info: TRegDataInfo;
  Name: string;
  Count: Integer;
begin
  Reg.WriteString('Text', 'hello, registry');
  Reg.WriteString('Empty', '');
  Reg.WriteExpandString('Path', '%SystemRoot%\System32');
  Reg.WriteInteger('Number', -123456);
  Reg.WriteInt64('Big', 9007199254740993);
  Reg.WriteBool('Flag', True);
  Reg.WriteFloat('Real', 2.5e-3);
  Reg.WriteDateTime('When', EncodeDate(2026, 11, 10) + EncodeTime(10, 30, 15, 0));
  Reg.WriteCurrency('Money', 1234.5678);
  Bytes[0] := 1;
  Bytes[1] := 2;
  Bytes[2] := 254;
  Bytes[3] := 255;
  Reg.WriteBinaryData('Bytes', Bytes, 4);
  Lines := TStringList.Create;
  Names := TStringList.Create;
  try
    Lines.Add('first');
    Lines.Add('second line');
    Lines.Add('third');
    Reg.WriteMultiSz('Lines', Lines);
    Reg.GetValueNames(Names);
    WriteLn('values: ', Sorted(Names));
    Names.Sort;
    for Name in Names do
    begin
      Reg.GetDataInfo(Name, Info);
      WriteLn('  ', Name, ': ', TypeNames[Reg.GetDataType(Name)], ', ', Info.DataSize, ' bytes, ', Reg.GetDataSize(Name));
    end;
    WriteLn('Text ''', Reg.ReadString('Text'), ''', Empty ''', Reg.ReadString('Empty'), ''', Path ''',
      Reg.ReadExpandString('Path'), ''', as a string ''', Reg.ReadString('Path'), '''');
    WriteLn('Number ', Reg.ReadInteger('Number'), ', Big ', Reg.ReadInt64('Big'), ', Flag ', Reg.ReadBool('Flag'),
      ', Real ', FloatToStr(Reg.ReadFloat('Real')), ', Money ', CurrToStr(Reg.ReadCurrency('Money')));
    WriteLn('When ', FormatDateTime('yyyy-mm-dd hh:nn:ss', Reg.ReadDateTime('When')), ', date ',
      FormatDateTime('yyyy-mm-dd', Reg.ReadDate('When')), ', time ', FormatDateTime('hh:nn:ss', Reg.ReadTime('When')));
    FillChar(Back, SizeOf(Back), 0);
    Count := Reg.ReadBinaryData('Bytes', Back, SizeOf(Back));
    WriteLn('Bytes ', Count, ': ', Back[0], ' ', Back[1], ' ', Back[2], ' ', Back[3], ' ', Back[4]);
    Lines.Clear;
    WriteLn('Lines ', Reg.ReadMultiSz('Lines', Lines), ': ', Lines.Count, ' ', Lines.CommaText, ', missing ',
      Reg.ReadMultiSz('Nothing', Lines), ' ', Lines.Count);
    Lines.Clear;
    Reg.WriteMultiSz('NoLines', Lines);
    Reg.ReadMultiSz('NoLines', Lines);
    WriteLn('NoLines ', Lines.Count, ', ', Reg.GetDataSize('NoLines'), ' bytes');

    WriteLn('ValueExists ', Reg.ValueExists('Text'), ' ', Reg.ValueExists('Nothing'), ', missing as a string ''',
      Reg.ReadString('Nothing'), ''', its type ', TypeNames[Reg.GetDataType('Nothing')], ', size ',
      Reg.GetDataSize('Nothing'));
    try
      Reg.ReadInteger('Nothing');
    except
      on E: ERegistryException do
        WriteLn('ReadInteger of nothing: ', E.ClassName, ' ', E.Message, ', LastError ', Reg.LastError,
          ', a message ', Reg.LastErrorMsg <> '');
    end;
    try
      Reg.ReadInteger('Text');
    except
      on E: ERegistryException do
        WriteLn('ReadInteger of a string: ', E.Message);
    end;
    try
      Reg.ReadString('Number');
    except
      on E: ERegistryException do
        WriteLn('ReadString of an integer: ', E.Message);
    end;
    try
      Reg.ReadFloat('Number');
    except
      on E: ERegistryException do
        WriteLn('ReadFloat of an integer: ', E.Message);
    end;
    try
      Reg.ReadFloat('Big');
    except
      on E: ERegistryException do
        WriteLn('ReadFloat of an Int64''s 8 bytes: ', E.Message);
    end;
    try
      Reg.ReadBinaryData('Bytes', Back, 2);
    except
      on E: ERegistryException do
        WriteLn('ReadBinaryData too small: ', E.Message);
    end;
    WriteLn('ReadBinaryData of nothing: ', Reg.ReadBinaryData('Nothing', Back, 8));

    Reg.RenameValue('Text', 'Renamed');
    WriteLn('RenameValue: ', Reg.ValueExists('Text'), ' ', Reg.ReadString('Renamed'), ', ', TypeNames[Reg.GetDataType('Renamed')]);
    Reg.RenameValue('Number', 'Renamed');
    WriteLn('onto a value there: ', Reg.ReadInteger('Number'), ' ', Reg.ReadString('Renamed'));
    WriteLn('DeleteValue: ', Reg.DeleteValue('Renamed'), ' ', Reg.ValueExists('Renamed'), ', again ',
      Reg.DeleteValue('Renamed'));
  finally
    Lines.Free;
    Names.Free;
  end;
end;

procedure Keys(Reg: TRegistry);
var
  Names: TStringList;
  Info: TRegKeyInfo;
begin
  Names := TStringList.Create;
  try
    WriteLn('CreateKey: ', Reg.CreateKey('Sub1'), ' ', Reg.CreateKey('Sub2\Deep\Deeper'), ', from the root ',
      Reg.CreateKey('\' + Base + '\Sub3'));
    Reg.GetKeyNames(Names);
    WriteLn('keys: ', Sorted(Names), ', HasSubKeys ', Reg.HasSubKeys);
    Reg.GetKeyInfo(Info);
    WriteLn('GetKeyInfo: ', Info.NumSubKeys, ' keys, ', Info.NumValues, ' values, longest key name ', Info.MaxSubKeyLen,
      ', a time ', (Info.FileTime.dwLowDateTime <> 0) or (Info.FileTime.dwHighDateTime <> 0));
    WriteLn('KeyExists: ', Reg.KeyExists('Sub2\Deep'), ' ', Reg.KeyExists('\' + Base + '\Sub2\Deep\Deeper'), ' ',
      Reg.KeyExists('Sub4'), ' ', Reg.KeyExists('\Sub1'));
    WriteLn('OpenKey Sub2: ', Reg.OpenKey('Sub2', False), ', path ends ', Copy(Reg.CurrentPath, Length(Base) + 1, MaxInt));
    WriteLn('then Deep: ', Reg.OpenKey('Deep', False), ', path ends ', Copy(Reg.CurrentPath, Length(Base) + 1, MaxInt));
    Reg.WriteString('In', 'deep');
    WriteLn('OpenKey missing: ', Reg.OpenKey('Missing', False), ', path kept ', Copy(Reg.CurrentPath, Length(Base) + 1, MaxInt));
    WriteLn('OpenKey from the root: ', Reg.OpenKey('\' + Base, False), ', path ', Reg.CurrentPath = Base);
    Reg.OpenKey('Sub1', False);
    Reg.WriteInteger('One', 1);
    Reg.OpenKey('\' + Base, False);
    Reg.MoveKey('Sub1', 'Moved', True);
    WriteLn('MoveKey: ', Reg.KeyExists('Sub1'), ' ', Reg.KeyExists('Moved'));
    Reg.OpenKey('Moved', False);
    WriteLn('  its value ', Reg.ReadInteger('One'));
    Reg.OpenKey('\' + Base, False);
    Reg.MoveKey('Sub2', 'Copied', False);
    WriteLn('MoveKey without deleting: ', Reg.KeyExists('Sub2'), ' ', Reg.KeyExists('Copied\Deep\Deeper'));
    Reg.OpenKey('Copied\Deep', False);
    WriteLn('  its value ', Reg.ReadString('In'));
    Reg.OpenKey('\' + Base, False);
    WriteLn('DeleteKey with subkeys: ', Reg.DeleteKey('Sub2'), ' ', Reg.KeyExists('Sub2'), ', again ',
      Reg.DeleteKey('Sub2'));
    Reg.CloseKey;
    WriteLn('CloseKey: ', Reg.CurrentKey = 0, ' ''', Reg.CurrentPath, '''');

    WriteLn('OpenKeyReadOnly: ', Reg.OpenKeyReadOnly(Base), ', Access ', IntToHex(Reg.Access, 8), ' KEY_READ ',
      Reg.Access = KEY_READ);
    WriteLn('  reads ', Reg.ReadBool('Flag'));
    try
      Reg.WriteInteger('Number', 2);
    except
      on E: ERegistryException do
        WriteLn('  WriteInteger: ', E.ClassName, ' ', E.Message);
    end;
    Reg.CloseKey;
    Reg.Access := KEY_ALL_ACCESS;
  finally
    Names.Free;
  end;
end;

procedure IniFile;
var
  Ini: TRegistryIniFile;
  Reg: TRegistry;
  Strings: TStringList;
  Stream: TBytesStream;
begin
  Ini := TRegistryIniFile.Create(Base + '\Ini');
  Reg := TRegistry.Create;
  Strings := TStringList.Create;
  Stream := TBytesStream.Create(TBytes.Create(10, 20, 30));
  try
    Ini.WriteString('Main', 'Name', 'Native Pascal');
    Ini.WriteInteger('Main', 'Count', 42);
    Ini.WriteBool('Main', 'Enabled', True);
    Ini.WriteFloat('Main', 'Ratio', 0.75);
    Ini.WriteDate('Dates', 'Day', EncodeDate(2026, 11, 10));
    Ini.WriteBinaryStream('Dates', 'Blob', Stream);
    Ini.WriteString('Other', 'Number', '17');
    Ini.WriteInteger('Other', 'Number', 18);
    WriteLn('Ini: ', Ini.ReadString('Main', 'Name', '?'), ', ', Ini.ReadInteger('Main', 'Count', 0), ', ',
      Ini.ReadBool('Main', 'Enabled', False), ', ', FloatToStr(Ini.ReadFloat('Main', 'Ratio', 0)), ', ',
      FormatDateTime('yyyy-mm-dd', Ini.ReadDate('Dates', 'Day', 0)));
    try
      Ini.ReadString('Main', 'Count', '?');
    except
      on E: ERegistryException do
        WriteLn('  an integer as a string: ', E.Message);
    end;
    WriteLn('  a string as an integer ', Ini.ReadInteger('Other', 'Number', 0), ', defaults ',
      Ini.ReadString('Main', 'None', 'none'), ' ', Ini.ReadInteger('None', 'None', -1), ' ',
      FloatToStr(Ini.ReadFloat('Main', 'None', 1.5)));
    try
      Ini.ReadFloat('Main', 'Name', 1.5);
    except
      on E: ERegistryException do
        WriteLn('  a string as a real: ', E.Message);
    end;
    Reg.OpenKey('\' + Base + '\Ini\Main', False);
    WriteLn('  in the registry: Count ', TypeNames[Reg.GetDataType('Count')], ', Ratio ',
      TypeNames[Reg.GetDataType('Ratio')], ', Name ', TypeNames[Reg.GetDataType('Name')]);
    Reg.OpenKey('\' + Base + '\Ini\Other', False);
    WriteLn('  Other\Number stays a string: ', TypeNames[Reg.GetDataType('Number')], ' ''', Reg.ReadString('Number'), '''');
    Reg.CloseKey;
    Stream.Clear;
    WriteLn('  ReadBinaryStream ', Ini.ReadBinaryStream('Dates', 'Blob', Stream), ' bytes, ', Stream.Bytes[0], ' ',
      Stream.Bytes[2]);
    Ini.ReadSections(Strings);
    WriteLn('  sections: ', Sorted(Strings));
    Ini.ReadSection('Main', Strings);
    WriteLn('  Main: ', Sorted(Strings));
    Ini.ReadSectionValues('Main', Strings);
    Strings.Sort;
    WriteLn('  Main''s values: ', Strings.CommaText);
    WriteLn('  SectionExists ', Ini.SectionExists('Main'), ' ', Ini.SectionExists('None'), ', ValueExists ',
      Ini.ValueExists('Main', 'Count'), ' ', Ini.ValueExists('Main', 'None'));
    Ini.DeleteKey('Main', 'Count');
    Ini.EraseSection('Other');
    Ini.UpdateFile;
    Ini.ReadSections(Strings);
    WriteLn('  after DeleteKey and EraseSection: ', Sorted(Strings), ', Count ', Ini.ValueExists('Main', 'Count'));
  finally
    Stream.Free;
    Strings.Free;
    Reg.Free;
    Ini.Free;
  end;
end;

var
  Reg: TRegistry;
begin
  Base := 'Software\NativePascal-Registry-' + TPath.GetFileNameWithoutExtension(TPath.GetRandomFileName);
  Reg := TRegistry.Create;
  try
    WriteLn('root ', Reg.RootKeyName, ', Access ', IntToHex(Reg.Access, 8), ', LazyWrite ', Reg.LazyWrite,
      ', no key ', Reg.CurrentKey = 0);
    WriteLn('OpenKey without creating: ', Reg.OpenKey(Base, False));
    WriteLn('OpenKey creating: ', Reg.OpenKey(Base, True), ', path ', Reg.CurrentPath = Base, ', a key ',
      Reg.CurrentKey <> 0);
    try
      Values(Reg);
      Keys(Reg);
      IniFile;
    finally
      Reg.CloseKey;
      WriteLn('DeleteKey: ', Reg.DeleteKey('\' + Base), ', KeyExists ', Reg.KeyExists('\' + Base));
    end;
    Reg.RootKey := HKEY_LOCAL_MACHINE;
    WriteLn('root ', Reg.RootKeyName, ', reads ', Reg.OpenKeyReadOnly('SOFTWARE\Microsoft\Windows NT\CurrentVersion'),
      ', a product name ', Reg.ReadString('ProductName') <> '');
  finally
    Reg.Free;
  end;
end.

(* Output:
root HKEY_CURRENT_USER, Access 000F003F, LazyWrite TRUE, no key TRUE
OpenKey without creating: FALSE
OpenKey creating: TRUE, path TRUE, a key TRUE
values: Big,Bytes,Empty,Flag,Lines,Money,Number,Path,Real,Text,When
  Big: rdInt64, 8 bytes, 8
  Bytes: rdBinary, 4 bytes, 4
  Empty: rdString, 2 bytes, 2
  Flag: rdInteger, 4 bytes, 4
  Lines: rdMultiString, 50 bytes, 50
  Money: rdBinary, 8 bytes, 8
  Number: rdInteger, 4 bytes, 4
  Path: rdExpandString, 44 bytes, 44
  Real: rdBinary, 8 bytes, 8
  Text: rdString, 32 bytes, 32
  When: rdBinary, 8 bytes, 8
Text 'hello, registry', Empty '', Path '%SystemRoot%\System32', as a string '%SystemRoot%\System32'
Number -123456, Big 9007199254740993, Flag TRUE, Real 0.0025, Money 1234.5678
When 2026-11-10 10:30:15, date 2026-11-10, time 10:30:15
Bytes 4: 1 2 254 255 0
Lines TRUE: 3 first,"second line",third, missing FALSE 0
NoLines 0, 2 bytes
ValueExists TRUE FALSE, missing as a string '', its type rdUnknown, size -1
ReadInteger of nothing: ERegistryException Failed to get data for 'Nothing', LastError 2, a message TRUE
ReadInteger of a string: Failed to get data for 'Text'
ReadString of an integer: Invalid data type for 'Number'
ReadFloat of an integer: Invalid data type for 'Number'
ReadFloat of an Int64's 8 bytes: Invalid data type for 'Big'
ReadBinaryData too small: Invalid data type for 'Bytes'
ReadBinaryData of nothing: 0
RenameValue: FALSE hello, registry, rdString
onto a value there: -123456 hello, registry
DeleteValue: TRUE FALSE, again FALSE
CreateKey: TRUE TRUE, from the root TRUE
keys: Sub1,Sub2,Sub3, HasSubKeys TRUE
GetKeyInfo: 3 keys, 11 values, longest key name 4, a time TRUE
KeyExists: TRUE TRUE FALSE FALSE
OpenKey Sub2: TRUE, path ends \Sub2
then Deep: TRUE, path ends \Sub2\Deep
OpenKey missing: FALSE, path kept \Sub2\Deep
OpenKey from the root: TRUE, path TRUE
MoveKey: FALSE TRUE
  its value 1
MoveKey without deleting: TRUE TRUE
  its value deep
DeleteKey with subkeys: TRUE FALSE, again FALSE
CloseKey: TRUE ''
OpenKeyReadOnly: TRUE, Access 00020019 KEY_READ TRUE
  reads TRUE
  WriteInteger: ERegistryException Failed to set data for 'Number'
Ini: Native Pascal, 42, TRUE, 0.75, 2026-11-10
  an integer as a string: Invalid data type for 'Count'
  a string as an integer 18, defaults none -1 1.5
  a string as a real: Failed to get data for 'Name'
  in the registry: Count rdInteger, Ratio rdBinary, Name rdString
  Other\Number stays a string: rdString '18'
  ReadBinaryStream 3 bytes, 10 30
  sections: Dates,Main,Other
  Main: Count,Enabled,Name,Ratio
  Main's values: Count,Count=dword:0000002A,Enabled,Enabled=1,Name,"Name=Native Pascal",Ratio,"Ratio=hex:00,00,00,00,00,00,E8,3F"
  SectionExists TRUE FALSE, ValueExists TRUE FALSE
  after DeleteKey and EraseSection: Dates,Main, Count FALSE
DeleteKey: TRUE, KeyExists FALSE
root HKEY_LOCAL_MACHINE, reads TRUE, a product name TRUE
*)
