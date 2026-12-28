program RegistryIniFileTypes;

{$APPTYPE CONSOLE}

{ TRegistryIniFile's reads of each type of value, its writes over each, and its section lists, as dcc64 37.0's (TO-DO-PAS
  "Native Pascal: TRegistryIniFile's Section Lists and an Integer Read as a String, as dcc64"), in a key of the test's
  own under HKEY_CURRENT_USER\Software (a name of its own for each run, so that runs side by side do not meet), deleted
  at the end. Values of every type, written by the registry's own function: each read method of each, a value read as
  TRegistry reads its type (ReadString of an integer, a real's bytes or a qword raising 'Invalid data type for ...',
  ReadFloat of a string raising, 'Failed to get data for ...' where the value has more bytes than the read takes), an
  integer also read from a REG_SZ's text, a Boolean as an integer and an Int64 as a string; ReadSectionValues' lines,
  each type written as dcc64 writes it, given to the list's Values after what the list holds (a line of the name
  replaced, or deleted for an empty value); ReadSection leaving the list as it is where the section is not there;
  each write over each type (an integer stays a string where the value is a REG_SZ, a real or a date is always binary,
  a Boolean and an Int64 are strings); ReadSections of a file without a name, the root key's. Left out: what dcc64
  gives of a binary value of one byte read as a string (an access violation), of a REG_DWORD of no bytes read as an
  integer (whatever its stack held) and of a REG_LINK's line (characters of no meaning before 'x:'). The output is
  dcc64's. }

uses
  Winapi.Windows, System.SysUtils, System.Classes, System.IOUtils, System.Win.Registry;

const
  TypeNames: array[TRegDataType] of string = ('rdUnknown', 'rdString', 'rdExpandString', 'rdInteger', 'rdBinary',
    'rdIntegerBE', 'rdLink', 'rdMultiString', 'rdInt64', 'rdNone');

var
  Key: string;
  Ini: TRegistryIniFile;
  Reg: TRegistry;
  Strings, Names: TStringList;
  Stream: TMemoryStream;

procedure Check(const Name: string; Action: TProc);
begin
  Write('  ', Name, ': ');
  try
    Action;
    WriteLn;
  except
    on E: Exception do
      WriteLn(E.ClassName, ' ''', E.Message, '''');
  end;
end;

{ A value of the section M written as it is, by the registry's own function. }
procedure Put(const Name: string; Kind: Cardinal; const Data; Size: Cardinal);
var
  Opened: HKEY;
begin
  if RegOpenKeyEx(HKEY_CURRENT_USER, PChar(Key + '\M'), 0, KEY_ALL_ACCESS, Opened) = ERROR_SUCCESS then
  begin
    if RegSetValueEx(Opened, PChar(Name), 0, Kind, @Data, Size) <> ERROR_SUCCESS then
      WriteLn('not written: ', Name);
    RegCloseKey(Opened);
  end
  else
    WriteLn('no section M');
end;

procedure PutString(const Name: string; Kind: Cardinal; const Text: string);
begin
  Put(Name, Kind, PChar(Text)^, (Length(Text) + 1) * SizeOf(Char));
end;

procedure Reads(const Name: string);
begin
  WriteLn(Name);
  Check('ReadString', procedure begin Write('''', Ini.ReadString('M', Name, '?'), '''') end);
  Check('ReadInteger', procedure begin Write(Ini.ReadInteger('M', Name, -1)) end);
  Check('ReadInt64', procedure begin Write(Ini.ReadInt64('M', Name, -2)) end);
  Check('ReadBool', procedure begin Write(Ini.ReadBool('M', Name, False), ' ', Ini.ReadBool('M', Name, True)) end);
  Check('ReadFloat', procedure begin Write(Ini.ReadFloat('M', Name, -1.5):0:4) end);
  Check('ReadDate', procedure begin Write(Ini.ReadDate('M', Name, -2.5):0:4) end);
  Check('ReadDateTime', procedure begin Write(Ini.ReadDateTime('M', Name, -3.5):0:4) end);
  Check('ReadTime', procedure begin Write(Ini.ReadTime('M', Name, -4.5):0:4) end);
  Stream.Clear;
  Check('ReadBinaryStream', procedure begin Write(Ini.ReadBinaryStream('M', Name, Stream), ' ', Stream.Size) end);
  Check('ValueExists', procedure begin Write(Ini.ValueExists('M', Name)) end);
end;

{ The values each write is given over: one of each type, the last one missing. }
procedure Values;
var
  Number: Cardinal;
  Big: UInt64;
  Real: Double;
begin
  PutString('WS', REG_SZ, 'text');
  PutString('WX', REG_EXPAND_SZ, '%X%');
  Number := 42;
  Put('WD', REG_DWORD, Number, 4);
  Big := 5000000000;
  Put('WQ', REG_QWORD, Big, 8);
  Real := 0.75;
  Put('WB', REG_BINARY, Real, 8);
  Put('WN', REG_NONE, Real, 4);
  Ini.DeleteKey('M', 'WM');
end;

procedure Writes(const Title: string; Action: TProc<string>);
const
  Names: array[0..6] of string = ('WS', 'WX', 'WD', 'WQ', 'WB', 'WN', 'WM');
var
  Name: string;
begin
  WriteLn(Title);
  Values;
  for Name in Names do
    Check(Name, procedure
      begin
        Action(Name);
        Reg.OpenKey('\' + Key + '\M', False);
        Write(TypeNames[Reg.GetDataType(Name)], ' ', Reg.GetDataSize(Name));
        if Reg.GetDataType(Name) = rdString then
          Write(' ''', Reg.ReadString(Name), '''');
        Reg.CloseKey;
      end);
end;

procedure Show(const Title: string);
begin
  WriteLn('  ', Title, ' [', Strings.Count, '] ', Strings.CommaText);
end;

var
  Number: Cardinal;
  Big: UInt64;
  Real: Double;
  Bytes: array[0..39] of Byte;
  Text: string;
  I: Integer;
begin
  Key := 'Software\NativePascal-RegistryIniFileTypes-' + TPath.GetFileNameWithoutExtension(TPath.GetRandomFileName);
  Reg := TRegistry.Create;
  Strings := TStringList.Create;
  Names := TStringList.Create;
  Stream := TMemoryStream.Create;
  try
    Reg.CreateKey('\' + Key + '\M');
    for I := 0 to High(Bytes) do
      Bytes[I] := I * 7;
    PutString('S1', REG_SZ, '17');
    PutString('S2', REG_SZ, 'text');
    PutString('S3', REG_SZ, '1.5');
    PutString('S4', REG_SZ, '');
    PutString('S5', REG_SZ, '-5');
    PutString('S6', REG_SZ, '9007199254740993');
    PutString('S7', REG_SZ, ' 1 ');
    PutString('S8', REG_SZ, '0x10');
    PutString('S9', REG_SZ, 'True');
    PutString('X1', REG_EXPAND_SZ, '%X%');
    PutString('X2', REG_EXPAND_SZ, '12');
    PutString('X3', REG_EXPAND_SZ, '1');
    Number := 42;
    Put('D1', REG_DWORD, Number, 4);
    Number := Cardinal(-7);
    Put('D2', REG_DWORD, Number, 4);
    Number := 0;
    Put('D3', REG_DWORD, Number, 4);
    Number := 1;
    Put('D4', REG_DWORD_BIG_ENDIAN, Number, 4);
    Big := 5000000000;
    Put('Q1', REG_QWORD, Big, 8);
    Big := 5;
    Put('Q2', REG_QWORD, Big, 8);
    Big := UInt64(-1);
    Put('Q3', REG_QWORD, Big, 8);
    Real := 0.75;
    Put('B1', REG_BINARY, Real, 8);
    Put('B2', REG_BINARY, Bytes, 4);
    Put('B3', REG_BINARY, Bytes, 0);
    Put('B4', REG_BINARY, Bytes, 40);
    Text := 'one'#0'two'#0#0;
    Put('M1', REG_MULTI_SZ, PChar(Text)^, Length(Text) * SizeOf(Char));
    Text := #0;
    Put('M2', REG_MULTI_SZ, PChar(Text)^, Length(Text) * SizeOf(Char));
    Put('N1', REG_NONE, Bytes, 4);
    Put('N2', REG_NONE, Bytes, 0);
    Put('R1', REG_RESOURCE_LIST, Bytes, 4);
    Put('U1', 77, Bytes, 4);
    Ini := TRegistryIniFile.Create(Key);
    try
      Ini.ReadSection('M', Names);
      Names.Sort;
      WriteLn('names ', Names.CommaText);
      Strings.Clear;
      Ini.ReadSectionValues('M', Strings);
      Strings.Sort;
      WriteLn('ReadSectionValues');
      for I := 0 to Strings.Count - 1 do
        WriteLn('  ', Strings[I]);
      for I := 0 to Names.Count - 1 do
        Reads(Names[I]);
      Reads('Missing');
      Ini.WriteString('Other', 'X', '1');
      Ini.WriteString('Other', 'Y', '2');
      WriteLn('lists');
      Strings.Clear;
      Strings.Add('kept');
      Ini.ReadSection('None', Strings);
      Show('ReadSection of a missing section');
      Ini.ReadSection('Other', Strings);
      Show('ReadSection');
      Ini.ReadSectionValues('Other', Strings);
      Show('then ReadSectionValues');
      Strings.Clear;
      Strings.Add('kept');
      Ini.ReadSectionValues('None', Strings);
      Show('ReadSectionValues of a missing section');
      Ini.ReadSectionValues('Other', Strings);
      Show('ReadSectionValues');
      Ini.ReadSectionValues('Other', Strings);
      Show('again');
      Strings.Clear;
      Strings.Add('S4=old');
      Strings.Add('D1=old');
      Strings.Add('B3=old');
      Strings.Add('kept');
      Ini.ReadSectionValues('M', Strings);
      WriteLn('  over S4, D1 and B3: [', Strings.Count, '] ', Strings[0], ' ', Strings[1], ' ', Strings.IndexOfName('S4'),
        ' ', Strings.IndexOfName('B3'));
      Strings.Clear;
      Strings.Add('kept');
      Ini.ReadSections(Strings);
      Strings.Sort;
      Show('ReadSections');
      Writes('WriteString', procedure(Name: string) begin Ini.WriteString('M', Name, '7') end);
      Writes('WriteInteger', procedure(Name: string) begin Ini.WriteInteger('M', Name, 7) end);
      Writes('WriteInt64', procedure(Name: string) begin Ini.WriteInt64('M', Name, 7) end);
      Writes('WriteBool', procedure(Name: string) begin Ini.WriteBool('M', Name, True) end);
      Writes('WriteFloat', procedure(Name: string) begin Ini.WriteFloat('M', Name, 2.5) end);
      Writes('WriteDate', procedure(Name: string) begin Ini.WriteDate('M', Name, 3) end);
      Writes('WriteDateTime', procedure(Name: string) begin Ini.WriteDateTime('M', Name, 3.5) end);
      Writes('WriteTime', procedure(Name: string) begin Ini.WriteTime('M', Name, 0.25) end);
    finally
      Ini.Free;
    end;
    Ini := TRegistryIniFile.Create('');
    try
      Strings.Clear;
      Strings.Add('kept');
      Ini.ReadSections(Strings);
      WriteLn('a file without a name: Software among its sections ', Strings.IndexOf('Software') >= 0, ', kept ',
        Strings.IndexOf('kept') >= 0);
    finally
      Ini.Free;
    end;
  finally
    Reg.DeleteKey('\' + Key);
    Write('deleted: ', Reg.KeyExists('\' + Key));
    WriteLn;
    Stream.Free;
    Names.Free;
    Strings.Free;
    Reg.Free;
  end;
end.

(* Output:
names B1,B2,B3,B4,D1,D2,D3,D4,M1,M2,N1,N2,Q1,Q2,Q3,R1,S1,S2,S3,S4,S5,S6,S7,S8,S9,U1,X1,X2,X3
ReadSectionValues
  B1=hex:00,00,00,00,00,00,E8,3F
  B2=hex:00,07,0E,15
  B4=hex:00,07,0E,15,1C,23,2A,31,38,3F,46,4D,54,5B,62,69,70,77,7E,85,8C,93,9A,A1,A8,AF,B6,BD,C4,CB,D2,D9,E0,E7,EE,F5,FC,03,0A,11
  D1=dword:0000002A
  D2=dword:FFFFFFF9
  D3=dword:00000000
  D4=dword:00000001
  M1=hex:6F,00,6E,00,65,00,00,00,74,00,77,00,6F,00,00,00,00,00
  M2=hex:00,00
  N1=hex:
  N2=hex:
  Q1=qword:12A05F200
  Q2=qword:00000005
  Q3=qword:FFFFFFFFFFFFFFFF
  R1=hex:00,07,0E,15
  S1=17
  S2=text
  S3=1.5
  S5=-5
  S6=9007199254740993
  S7= 1 
  S8=0x10
  S9=True
  U1=hex:00,07,0E,15
  X1=%X%
  X2=12
  X3=1
B1
  ReadString: 'ERegistryException 'Invalid data type for 'B1''
  ReadInteger: ERegistryException 'Failed to get data for 'B1''
  ReadInt64: ERegistryException 'Invalid data type for 'B1''
  ReadBool: ERegistryException 'Failed to get data for 'B1''
  ReadFloat: 0.7500
  ReadDate: 0.7500
  ReadDateTime: 0.7500
  ReadTime: 0.7500
  ReadBinaryStream: 8 8
  ValueExists: TRUE
B2
  ReadString: 'ERegistryException 'Invalid data type for 'B2''
  ReadInteger: ERegistryException 'Invalid data type for 'B2''
  ReadInt64: ERegistryException 'Invalid data type for 'B2''
  ReadBool: ERegistryException 'Invalid data type for 'B2''
  ReadFloat: ERegistryException 'Invalid data type for 'B2''
  ReadDate: ERegistryException 'Invalid data type for 'B2''
  ReadDateTime: ERegistryException 'Invalid data type for 'B2''
  ReadTime: ERegistryException 'Invalid data type for 'B2''
  ReadBinaryStream: 4 4
  ValueExists: TRUE
B3
  ReadString: ''
  ReadInteger: ERegistryException 'Invalid data type for 'B3''
  ReadInt64: -2
  ReadBool: ERegistryException 'Invalid data type for 'B3''
  ReadFloat: ERegistryException 'Invalid data type for 'B3''
  ReadDate: ERegistryException 'Invalid data type for 'B3''
  ReadDateTime: ERegistryException 'Invalid data type for 'B3''
  ReadTime: ERegistryException 'Invalid data type for 'B3''
  ReadBinaryStream: 0 0
  ValueExists: TRUE
B4
  ReadString: 'ERegistryException 'Invalid data type for 'B4''
  ReadInteger: ERegistryException 'Failed to get data for 'B4''
  ReadInt64: ERegistryException 'Invalid data type for 'B4''
  ReadBool: ERegistryException 'Failed to get data for 'B4''
  ReadFloat: ERegistryException 'Failed to get data for 'B4''
  ReadDate: ERegistryException 'Failed to get data for 'B4''
  ReadDateTime: ERegistryException 'Failed to get data for 'B4''
  ReadTime: ERegistryException 'Failed to get data for 'B4''
  ReadBinaryStream: 40 40
  ValueExists: TRUE
D1
  ReadString: 'ERegistryException 'Invalid data type for 'D1''
  ReadInteger: 42
  ReadInt64: ERegistryException 'Invalid data type for 'D1''
  ReadBool: TRUE TRUE
  ReadFloat: ERegistryException 'Invalid data type for 'D1''
  ReadDate: ERegistryException 'Invalid data type for 'D1''
  ReadDateTime: ERegistryException 'Invalid data type for 'D1''
  ReadTime: ERegistryException 'Invalid data type for 'D1''
  ReadBinaryStream: 4 0
  ValueExists: TRUE
D2
  ReadString: 'ERegistryException 'Invalid data type for 'D2''
  ReadInteger: -7
  ReadInt64: ERegistryException 'Invalid data type for 'D2''
  ReadBool: TRUE TRUE
  ReadFloat: ERegistryException 'Invalid data type for 'D2''
  ReadDate: ERegistryException 'Invalid data type for 'D2''
  ReadDateTime: ERegistryException 'Invalid data type for 'D2''
  ReadTime: ERegistryException 'Invalid data type for 'D2''
  ReadBinaryStream: 4 0
  ValueExists: TRUE
D3
  ReadString: 'ERegistryException 'Invalid data type for 'D3''
  ReadInteger: 0
  ReadInt64: ERegistryException 'Invalid data type for 'D3''
  ReadBool: FALSE FALSE
  ReadFloat: ERegistryException 'Invalid data type for 'D3''
  ReadDate: ERegistryException 'Invalid data type for 'D3''
  ReadDateTime: ERegistryException 'Invalid data type for 'D3''
  ReadTime: ERegistryException 'Invalid data type for 'D3''
  ReadBinaryStream: 4 0
  ValueExists: TRUE
D4
  ReadString: 'ERegistryException 'Invalid data type for 'D4''
  ReadInteger: 1
  ReadInt64: ERegistryException 'Invalid data type for 'D4''
  ReadBool: TRUE TRUE
  ReadFloat: ERegistryException 'Invalid data type for 'D4''
  ReadDate: ERegistryException 'Invalid data type for 'D4''
  ReadDateTime: ERegistryException 'Invalid data type for 'D4''
  ReadTime: ERegistryException 'Invalid data type for 'D4''
  ReadBinaryStream: 4 0
  ValueExists: TRUE
M1
  ReadString: 'ERegistryException 'Invalid data type for 'M1''
  ReadInteger: ERegistryException 'Failed to get data for 'M1''
  ReadInt64: ERegistryException 'Invalid data type for 'M1''
  ReadBool: ERegistryException 'Failed to get data for 'M1''
  ReadFloat: ERegistryException 'Failed to get data for 'M1''
  ReadDate: ERegistryException 'Failed to get data for 'M1''
  ReadDateTime: ERegistryException 'Failed to get data for 'M1''
  ReadTime: ERegistryException 'Failed to get data for 'M1''
  ReadBinaryStream: 18 18
  ValueExists: TRUE
M2
  ReadString: 'ERegistryException 'Invalid data type for 'M2''
  ReadInteger: ERegistryException 'Invalid data type for 'M2''
  ReadInt64: ERegistryException 'Invalid data type for 'M2''
  ReadBool: ERegistryException 'Invalid data type for 'M2''
  ReadFloat: ERegistryException 'Invalid data type for 'M2''
  ReadDate: ERegistryException 'Invalid data type for 'M2''
  ReadDateTime: ERegistryException 'Invalid data type for 'M2''
  ReadTime: ERegistryException 'Invalid data type for 'M2''
  ReadBinaryStream: 2 2
  ValueExists: TRUE
N1
  ReadString: 'ERegistryException 'Invalid data type for 'N1''
  ReadInteger: ERegistryException 'Invalid data type for 'N1''
  ReadInt64: ERegistryException 'Invalid data type for 'N1''
  ReadBool: ERegistryException 'Invalid data type for 'N1''
  ReadFloat: ERegistryException 'Invalid data type for 'N1''
  ReadDate: ERegistryException 'Invalid data type for 'N1''
  ReadDateTime: ERegistryException 'Invalid data type for 'N1''
  ReadTime: ERegistryException 'Invalid data type for 'N1''
  ReadBinaryStream: 4 0
  ValueExists: TRUE
N2
  ReadString: ''
  ReadInteger: ERegistryException 'Invalid data type for 'N2''
  ReadInt64: -2
  ReadBool: ERegistryException 'Invalid data type for 'N2''
  ReadFloat: ERegistryException 'Invalid data type for 'N2''
  ReadDate: ERegistryException 'Invalid data type for 'N2''
  ReadDateTime: ERegistryException 'Invalid data type for 'N2''
  ReadTime: ERegistryException 'Invalid data type for 'N2''
  ReadBinaryStream: 0 0
  ValueExists: TRUE
Q1
  ReadString: 'ERegistryException 'Invalid data type for 'Q1''
  ReadInteger: ERegistryException 'Failed to get data for 'Q1''
  ReadInt64: ERegistryException 'Invalid data type for 'Q1''
  ReadBool: ERegistryException 'Failed to get data for 'Q1''
  ReadFloat: ERegistryException 'Invalid data type for 'Q1''
  ReadDate: ERegistryException 'Invalid data type for 'Q1''
  ReadDateTime: ERegistryException 'Invalid data type for 'Q1''
  ReadTime: ERegistryException 'Invalid data type for 'Q1''
  ReadBinaryStream: 8 0
  ValueExists: TRUE
Q2
  ReadString: 'ERegistryException 'Invalid data type for 'Q2''
  ReadInteger: ERegistryException 'Failed to get data for 'Q2''
  ReadInt64: ERegistryException 'Invalid data type for 'Q2''
  ReadBool: ERegistryException 'Failed to get data for 'Q2''
  ReadFloat: ERegistryException 'Invalid data type for 'Q2''
  ReadDate: ERegistryException 'Invalid data type for 'Q2''
  ReadDateTime: ERegistryException 'Invalid data type for 'Q2''
  ReadTime: ERegistryException 'Invalid data type for 'Q2''
  ReadBinaryStream: 8 0
  ValueExists: TRUE
Q3
  ReadString: 'ERegistryException 'Invalid data type for 'Q3''
  ReadInteger: ERegistryException 'Failed to get data for 'Q3''
  ReadInt64: ERegistryException 'Invalid data type for 'Q3''
  ReadBool: ERegistryException 'Failed to get data for 'Q3''
  ReadFloat: ERegistryException 'Invalid data type for 'Q3''
  ReadDate: ERegistryException 'Invalid data type for 'Q3''
  ReadDateTime: ERegistryException 'Invalid data type for 'Q3''
  ReadTime: ERegistryException 'Invalid data type for 'Q3''
  ReadBinaryStream: 8 0
  ValueExists: TRUE
R1
  ReadString: 'ERegistryException 'Invalid data type for 'R1''
  ReadInteger: ERegistryException 'Invalid data type for 'R1''
  ReadInt64: ERegistryException 'Invalid data type for 'R1''
  ReadBool: ERegistryException 'Invalid data type for 'R1''
  ReadFloat: ERegistryException 'Invalid data type for 'R1''
  ReadDate: ERegistryException 'Invalid data type for 'R1''
  ReadDateTime: ERegistryException 'Invalid data type for 'R1''
  ReadTime: ERegistryException 'Invalid data type for 'R1''
  ReadBinaryStream: 4 4
  ValueExists: TRUE
S1
  ReadString: '17'
  ReadInteger: 17
  ReadInt64: 17
  ReadBool: TRUE TRUE
  ReadFloat: ERegistryException 'Invalid data type for 'S1''
  ReadDate: ERegistryException 'Invalid data type for 'S1''
  ReadDateTime: ERegistryException 'Invalid data type for 'S1''
  ReadTime: ERegistryException 'Invalid data type for 'S1''
  ReadBinaryStream: 6 0
  ValueExists: TRUE
S2
  ReadString: 'text'
  ReadInteger: -1
  ReadInt64: -2
  ReadBool: FALSE TRUE
  ReadFloat: ERegistryException 'Failed to get data for 'S2''
  ReadDate: ERegistryException 'Failed to get data for 'S2''
  ReadDateTime: ERegistryException 'Failed to get data for 'S2''
  ReadTime: ERegistryException 'Failed to get data for 'S2''
  ReadBinaryStream: 10 0
  ValueExists: TRUE
S3
  ReadString: '1.5'
  ReadInteger: -1
  ReadInt64: -2
  ReadBool: FALSE TRUE
  ReadFloat: ERegistryException 'Invalid data type for 'S3''
  ReadDate: ERegistryException 'Invalid data type for 'S3''
  ReadDateTime: ERegistryException 'Invalid data type for 'S3''
  ReadTime: ERegistryException 'Invalid data type for 'S3''
  ReadBinaryStream: 8 0
  ValueExists: TRUE
S4
  ReadString: ''
  ReadInteger: -1
  ReadInt64: -2
  ReadBool: FALSE TRUE
  ReadFloat: ERegistryException 'Invalid data type for 'S4''
  ReadDate: ERegistryException 'Invalid data type for 'S4''
  ReadDateTime: ERegistryException 'Invalid data type for 'S4''
  ReadTime: ERegistryException 'Invalid data type for 'S4''
  ReadBinaryStream: 2 0
  ValueExists: TRUE
S5
  ReadString: '-5'
  ReadInteger: -5
  ReadInt64: -5
  ReadBool: TRUE TRUE
  ReadFloat: ERegistryException 'Invalid data type for 'S5''
  ReadDate: ERegistryException 'Invalid data type for 'S5''
  ReadDateTime: ERegistryException 'Invalid data type for 'S5''
  ReadTime: ERegistryException 'Invalid data type for 'S5''
  ReadBinaryStream: 6 0
  ValueExists: TRUE
S6
  ReadString: '9007199254740993'
  ReadInteger: -1
  ReadInt64: 9007199254740993
  ReadBool: FALSE TRUE
  ReadFloat: ERegistryException 'Failed to get data for 'S6''
  ReadDate: ERegistryException 'Failed to get data for 'S6''
  ReadDateTime: ERegistryException 'Failed to get data for 'S6''
  ReadTime: ERegistryException 'Failed to get data for 'S6''
  ReadBinaryStream: 34 0
  ValueExists: TRUE
S7
  ReadString: ' 1 '
  ReadInteger: -1
  ReadInt64: -2
  ReadBool: FALSE TRUE
  ReadFloat: ERegistryException 'Invalid data type for 'S7''
  ReadDate: ERegistryException 'Invalid data type for 'S7''
  ReadDateTime: ERegistryException 'Invalid data type for 'S7''
  ReadTime: ERegistryException 'Invalid data type for 'S7''
  ReadBinaryStream: 8 0
  ValueExists: TRUE
S8
  ReadString: '0x10'
  ReadInteger: 16
  ReadInt64: 16
  ReadBool: TRUE TRUE
  ReadFloat: ERegistryException 'Failed to get data for 'S8''
  ReadDate: ERegistryException 'Failed to get data for 'S8''
  ReadDateTime: ERegistryException 'Failed to get data for 'S8''
  ReadTime: ERegistryException 'Failed to get data for 'S8''
  ReadBinaryStream: 10 0
  ValueExists: TRUE
S9
  ReadString: 'True'
  ReadInteger: -1
  ReadInt64: -2
  ReadBool: FALSE TRUE
  ReadFloat: ERegistryException 'Failed to get data for 'S9''
  ReadDate: ERegistryException 'Failed to get data for 'S9''
  ReadDateTime: ERegistryException 'Failed to get data for 'S9''
  ReadTime: ERegistryException 'Failed to get data for 'S9''
  ReadBinaryStream: 10 0
  ValueExists: TRUE
U1
  ReadString: 'ERegistryException 'Invalid data type for 'U1''
  ReadInteger: ERegistryException 'Invalid data type for 'U1''
  ReadInt64: ERegistryException 'Invalid data type for 'U1''
  ReadBool: ERegistryException 'Invalid data type for 'U1''
  ReadFloat: ERegistryException 'Invalid data type for 'U1''
  ReadDate: ERegistryException 'Invalid data type for 'U1''
  ReadDateTime: ERegistryException 'Invalid data type for 'U1''
  ReadTime: ERegistryException 'Invalid data type for 'U1''
  ReadBinaryStream: 4 4
  ValueExists: TRUE
X1
  ReadString: '%X%'
  ReadInteger: ERegistryException 'Failed to get data for 'X1''
  ReadInt64: -2
  ReadBool: ERegistryException 'Failed to get data for 'X1''
  ReadFloat: ERegistryException 'Invalid data type for 'X1''
  ReadDate: ERegistryException 'Invalid data type for 'X1''
  ReadDateTime: ERegistryException 'Invalid data type for 'X1''
  ReadTime: ERegistryException 'Invalid data type for 'X1''
  ReadBinaryStream: 8 0
  ValueExists: TRUE
X2
  ReadString: '12'
  ReadInteger: ERegistryException 'Failed to get data for 'X2''
  ReadInt64: 12
  ReadBool: ERegistryException 'Failed to get data for 'X2''
  ReadFloat: ERegistryException 'Invalid data type for 'X2''
  ReadDate: ERegistryException 'Invalid data type for 'X2''
  ReadDateTime: ERegistryException 'Invalid data type for 'X2''
  ReadTime: ERegistryException 'Invalid data type for 'X2''
  ReadBinaryStream: 6 0
  ValueExists: TRUE
X3
  ReadString: '1'
  ReadInteger: ERegistryException 'Invalid data type for 'X3''
  ReadInt64: 1
  ReadBool: ERegistryException 'Invalid data type for 'X3''
  ReadFloat: ERegistryException 'Invalid data type for 'X3''
  ReadDate: ERegistryException 'Invalid data type for 'X3''
  ReadDateTime: ERegistryException 'Invalid data type for 'X3''
  ReadTime: ERegistryException 'Invalid data type for 'X3''
  ReadBinaryStream: 4 0
  ValueExists: TRUE
Missing
  ReadString: '?'
  ReadInteger: -1
  ReadInt64: -2
  ReadBool: FALSE TRUE
  ReadFloat: -1.5000
  ReadDate: -2.5000
  ReadDateTime: -3.5000
  ReadTime: -4.5000
  ReadBinaryStream: 0 0
  ValueExists: FALSE
lists
  ReadSection of a missing section [1] kept
  ReadSection [2] X,Y
  then ReadSectionValues [4] X,Y,X=1,Y=2
  ReadSectionValues of a missing section [1] kept
  ReadSectionValues [3] kept,X=1,Y=2
  again [3] kept,X=1,Y=2
  over S4, D1 and B3: [28] D1=dword:0000002A kept -1 -1
  ReadSections [2] M,Other
WriteString
  WS: rdString 4 '7'
  WX: rdString 4 '7'
  WD: rdString 4 '7'
  WQ: rdString 4 '7'
  WB: rdString 4 '7'
  WN: rdString 4 '7'
  WM: rdString 4 '7'
WriteInteger
  WS: rdString 4 '7'
  WX: rdInteger 4
  WD: rdInteger 4
  WQ: rdInteger 4
  WB: rdInteger 4
  WN: rdInteger 4
  WM: rdInteger 4
WriteInt64
  WS: rdString 4 '7'
  WX: rdString 4 '7'
  WD: rdString 4 '7'
  WQ: rdString 4 '7'
  WB: rdString 4 '7'
  WN: rdString 4 '7'
  WM: rdString 4 '7'
WriteBool
  WS: rdString 4 '1'
  WX: rdString 4 '1'
  WD: rdString 4 '1'
  WQ: rdString 4 '1'
  WB: rdString 4 '1'
  WN: rdString 4 '1'
  WM: rdString 4 '1'
WriteFloat
  WS: rdBinary 8
  WX: rdBinary 8
  WD: rdBinary 8
  WQ: rdBinary 8
  WB: rdBinary 8
  WN: rdBinary 8
  WM: rdBinary 8
WriteDate
  WS: rdBinary 8
  WX: rdBinary 8
  WD: rdBinary 8
  WQ: rdBinary 8
  WB: rdBinary 8
  WN: rdBinary 8
  WM: rdBinary 8
WriteDateTime
  WS: rdBinary 8
  WX: rdBinary 8
  WD: rdBinary 8
  WQ: rdBinary 8
  WB: rdBinary 8
  WN: rdBinary 8
  WM: rdBinary 8
WriteTime
  WS: rdBinary 8
  WX: rdBinary 8
  WD: rdBinary 8
  WQ: rdBinary 8
  WB: rdBinary 8
  WN: rdBinary 8
  WM: rdBinary 8
a file without a name: Software among its sections TRUE, kept FALSE
deleted: FALSE
*)
