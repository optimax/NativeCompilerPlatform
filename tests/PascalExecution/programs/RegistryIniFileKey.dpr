program RegistryIniFileKey;

{$APPTYPE CONSOLE}

{ TRegistryIniFile's empty section and its file's key, as dcc64 37.0's (TO-DO-PAS "Native Pascal: TRegistryIniFile With
  an Empty Section, as dcc64"), in a key of the test's own under HKEY_CURRENT_USER\Software (a name of its own for each
  run, so that runs side by side do not meet), deleted at the end: the file's key created when the object is made; the
  empty section the file's key itself, its values written, read, listed and deleted there, SectionExists true of a
  section with values only; EraseSection of the empty section deleting the file's key with its sections, after which
  the object opens no section: each read method gives its default and each write method raises ERegistryException
  'Failed to create key ' and the section's name, the empty section's and another's alike, also once the key is made
  again from outside; another object made on that key writing there again. The output is dcc64's. }

uses
  Winapi.Windows, System.SysUtils, System.Classes, System.IOUtils, System.Win.Registry;

var
  Key: string;
  Ini: TRegistryIniFile;
  Reg: TRegistry;
  Strings: TStringList;
  Stream: TMemoryStream;
  Bytes: array[0..3] of Byte;

procedure Check(const Name: string; Action: TProc);
begin
  Write(Name, ': ');
  try
    Action;
    WriteLn('done');
  except
    on E: Exception do
      WriteLn(E.ClassName, ' ''', E.Message, '''');
  end;
end;

{ The file's key: whether it is there, its values and its subkeys. }
procedure ShowKey;
var
  Names: TStringList;
begin
  Names := TStringList.Create;
  try
    Write('key ', Reg.KeyExists(Key));
    if Reg.OpenKeyReadOnly(Key) then
    begin
      Reg.GetValueNames(Names);
      Names.Sort;
      Write(', values (', Names.CommaText, ')');
      Reg.GetKeyNames(Names);
      Names.Sort;
      Write(', sections (', Names.CommaText, ')');
      Reg.CloseKey;
    end;
    WriteLn;
  finally
    Names.Free;
  end;
end;

{ Each read and write method given the section, which the object no longer opens. }
procedure Every(const Section: string);
begin
  WriteLn('section ''', Section, '''');
  Check('  ReadString', procedure begin Write(Ini.ReadString(Section, 'A', 'none'), ' ') end);
  Check('  ReadInteger', procedure begin Write(Ini.ReadInteger(Section, 'N', -1), ' ') end);
  Check('  ReadInt64', procedure begin Write(Ini.ReadInt64(Section, 'N', -2), ' ') end);
  Check('  ReadBool', procedure begin Write(Ini.ReadBool(Section, 'N', True), ' ') end);
  Check('  ReadFloat', procedure begin Write(Ini.ReadFloat(Section, 'F', 1.5):0:2, ' ') end);
  Check('  ReadDate', procedure begin Write(Ini.ReadDate(Section, 'F', 2):0:2, ' ') end);
  Check('  ReadDateTime', procedure begin Write(Ini.ReadDateTime(Section, 'F', 3.25):0:2, ' ') end);
  Check('  ReadTime', procedure begin Write(Ini.ReadTime(Section, 'F', 0.5):0:2, ' ') end);
  Check('  ReadBinaryStream', procedure begin Write(Ini.ReadBinaryStream(Section, 'B', Stream), ' ') end);
  Strings.Clear;
  Check('  ReadSection', procedure begin Ini.ReadSection(Section, Strings); Write(Strings.Count, ' ') end);
  Check('  ReadSectionValues', procedure begin Ini.ReadSectionValues(Section, Strings); Write(Strings.Count, ' ') end);
  Check('  SectionExists', procedure begin Write(Ini.SectionExists(Section), ' ') end);
  Check('  ValueExists', procedure begin Write(Ini.ValueExists(Section, 'A'), ' ') end);
  Check('  WriteString', procedure begin Ini.WriteString(Section, 'A', 'text') end);
  Check('  WriteInteger', procedure begin Ini.WriteInteger(Section, 'N', 5) end);
  Check('  WriteInt64', procedure begin Ini.WriteInt64(Section, 'N', 6) end);
  Check('  WriteBool', procedure begin Ini.WriteBool(Section, 'N', False) end);
  Check('  WriteFloat', procedure begin Ini.WriteFloat(Section, 'F', 2.5) end);
  Check('  WriteDate', procedure begin Ini.WriteDate(Section, 'F', 2) end);
  Check('  WriteDateTime', procedure begin Ini.WriteDateTime(Section, 'F', 3.25) end);
  Check('  WriteTime', procedure begin Ini.WriteTime(Section, 'F', 0.5) end);
  Stream.Clear;
  Stream.WriteBuffer(Bytes, 4);
  Stream.Position := 0;
  Check('  WriteBinaryStream', procedure begin Ini.WriteBinaryStream(Section, 'B', Stream) end);
  Check('  DeleteKey', procedure begin Ini.DeleteKey(Section, 'A') end);
  Check('  EraseSection', procedure begin Ini.EraseSection(Section) end);
  Write('  ');
  ShowKey;
end;

begin
  Key := 'Software\NativePascal-RegistryIniFileKey-' + TPath.GetFileNameWithoutExtension(TPath.GetRandomFileName);
  Reg := TRegistry.Create;
  Strings := TStringList.Create;
  Stream := TMemoryStream.Create;
  Bytes[0] := 1;
  Bytes[1] := 2;
  Bytes[2] := 3;
  Bytes[3] := 4;
  try
    Write('before: ');
    ShowKey;
    Ini := TRegistryIniFile.Create(Key);
    try
      Write('made: ');
      ShowKey;
      Ini.WriteString('', 'A', 'top');
      Ini.WriteInteger('', 'N', 9);
      Ini.WriteString('Main', 'Name', 'main');
      Reg.CreateKey(Key + '\Empty');
      Write('written: ');
      ShowKey;
      Strings.Clear;
      Ini.ReadSection('', Strings);
      Strings.Sort;
      WriteLn('empty section: ', Ini.ReadString('', 'A', 'none'), ' ', Ini.ReadInteger('', 'N', -1), ' ',
        Ini.ValueExists('', 'A'), ' ', Ini.ValueExists('', 'Name'), ' ', Strings.CommaText);
      Ini.ReadSections(Strings);
      Strings.Sort;
      WriteLn('sections ', Strings.CommaText, ', SectionExists ', Ini.SectionExists(''), ' ',
        Ini.SectionExists('Main'), ' ', Ini.SectionExists('Empty'), ' ', Ini.SectionExists('None'));
      Ini.DeleteKey('', 'N');
      Write('DeleteKey: ');
      ShowKey;
      Ini.EraseSection('Empty');
      Write('EraseSection: ');
      ShowKey;
      Ini.EraseSection('');
      Write('EraseSection of the empty section: ');
      ShowKey;
      Every('');
      Every('Main');
      Strings.Clear;
      Ini.ReadSections(Strings);
      WriteLn('sections ', Strings.Count);
      Reg.CreateKey(Key);
      Write('made again from outside: ');
      ShowKey;
      Check('WriteString', procedure begin Ini.WriteString('', 'A', 'again') end);
      Check('WriteString', procedure begin Ini.WriteString('Main', 'A', 'again') end);
      WriteLn(Ini.ReadString('', 'A', 'none'), ' ', Ini.SectionExists(''));
      ShowKey;
    finally
      Ini.Free;
    end;
    Ini := TRegistryIniFile.Create(Key);
    try
      Ini.WriteString('', 'A', 'another');
      Ini.WriteString('Main', 'A', 'another');
      WriteLn('another object: ', Ini.ReadString('', 'A', 'none'), ' ', Ini.ReadString('Main', 'A', 'none'));
      ShowKey;
    finally
      Ini.Free;
    end;
  finally
    Reg.DeleteKey(Key);
    Write('deleted: ');
    ShowKey;
    Stream.Free;
    Strings.Free;
    Reg.Free;
  end;
end.

(* Output:
before: key FALSE
made: key TRUE, values (), sections ()
written: key TRUE, values (A,N), sections (Empty,Main)
empty section: top 9 TRUE FALSE A,N
sections Empty,Main, SectionExists TRUE TRUE FALSE FALSE
DeleteKey: key TRUE, values (A), sections (Empty,Main)
EraseSection: key TRUE, values (A), sections (Main)
EraseSection of the empty section: key FALSE
section ''
  ReadString: none done
  ReadInteger: -1 done
  ReadInt64: -2 done
  ReadBool: TRUE done
  ReadFloat: 1.50 done
  ReadDate: 2.00 done
  ReadDateTime: 3.25 done
  ReadTime: 0.50 done
  ReadBinaryStream: 0 done
  ReadSection: 0 done
  ReadSectionValues: 0 done
  SectionExists: FALSE done
  ValueExists: FALSE done
  WriteString: ERegistryException 'Failed to create key '
  WriteInteger: ERegistryException 'Failed to create key '
  WriteInt64: ERegistryException 'Failed to create key '
  WriteBool: ERegistryException 'Failed to create key '
  WriteFloat: ERegistryException 'Failed to create key '
  WriteDate: ERegistryException 'Failed to create key '
  WriteDateTime: ERegistryException 'Failed to create key '
  WriteTime: ERegistryException 'Failed to create key '
  WriteBinaryStream: ERegistryException 'Failed to create key '
  DeleteKey: done
  EraseSection: done
  key FALSE
section 'Main'
  ReadString: none done
  ReadInteger: -1 done
  ReadInt64: -2 done
  ReadBool: TRUE done
  ReadFloat: 1.50 done
  ReadDate: 2.00 done
  ReadDateTime: 3.25 done
  ReadTime: 0.50 done
  ReadBinaryStream: 0 done
  ReadSection: 0 done
  ReadSectionValues: 0 done
  SectionExists: FALSE done
  ValueExists: FALSE done
  WriteString: ERegistryException 'Failed to create key Main'
  WriteInteger: ERegistryException 'Failed to create key Main'
  WriteInt64: ERegistryException 'Failed to create key Main'
  WriteBool: ERegistryException 'Failed to create key Main'
  WriteFloat: ERegistryException 'Failed to create key Main'
  WriteDate: ERegistryException 'Failed to create key Main'
  WriteDateTime: ERegistryException 'Failed to create key Main'
  WriteTime: ERegistryException 'Failed to create key Main'
  WriteBinaryStream: ERegistryException 'Failed to create key Main'
  DeleteKey: done
  EraseSection: done
  key FALSE
sections 0
made again from outside: key TRUE, values (), sections ()
WriteString: ERegistryException 'Failed to create key '
WriteString: ERegistryException 'Failed to create key Main'
none FALSE
key TRUE, values (), sections ()
another object: another another
key TRUE, values (A), sections (Main)
deleted: key FALSE
*)
