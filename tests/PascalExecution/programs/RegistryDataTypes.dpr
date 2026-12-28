program RegistryDataTypes;
{ System.Win.Registry's TRegDataType with Delphi 13's values, as dcc64 37.0's (TO-DO-PAS "Compile VCL: The Run-Time Library's
  Names the VCL Uses That npas's Units Lack", Vcl.Forms' rdIntegerBE): the enumeration's values in order, and values of
  each registry type written with RegSetValueEx in a key of the test's own under HKEY_CURRENT_USER\Software (a name of its
  own for each run), read back through GetDataType, GetDataInfo, GetDataSize, ReadInteger, ReadString, ReadBinaryData and
  ReadInt64, a big-endian DWORD read as an integer, the types it has no value for (resource lists) as rdUnknown and read as
  bytes; the key deleted at the end. }
{$APPTYPE CONSOLE}

uses
  Winapi.Windows, System.SysUtils, System.Win.Registry;

const
  Names: array[0..8] of string = ('None', 'BigEndian', 'Link', 'Resources', 'Full', 'Requirements', 'Odd', 'Dword', 'Qword');
  Types: array[0..8] of Cardinal = (0, 5, 6, 8, 9, 10, 77, 4, 11);

var
  Reg: TRegistry;
  Base: string;
  I, J: Integer;
  Data: array[0..7] of Byte;
  Buffer: array[0..15] of Byte;
  Info: TRegDataInfo;
  T: TRegDataType;
  Line: string;
begin
  for T := Low(TRegDataType) to High(TRegDataType) do
    Write(Ord(T), ' ');
  WriteLn(Ord(High(TRegDataType)), ' ', Ord(rdIntegerBE), ' ', Ord(rdLink), ' ', Ord(rdNone), ' ', Ord(rdMultiString), ' ',
    Ord(rdInt64));
  Base := 'Software\NativePascal-RegistryDataTypes-' + IntToStr(GetCurrentProcessId) + '-' + IntToStr(GetTickCount);
  Reg := TRegistry.Create;
  try
    Reg.RootKey := HKEY_CURRENT_USER;
    Reg.OpenKey(Base, True);
    Data[0] := 255; Data[1] := 255; Data[2] := 255; Data[3] := 255; Data[4] := 3; Data[5] := 4; Data[6] := 5; Data[7] := 6;
    for I := 0 to High(Names) do
    begin
      J := 4;
      if Types[I] = 11 then J := 8;
      WriteLn(Names[I], ' set ', RegSetValueEx(Reg.CurrentKey, PChar(Names[I]), 0, Types[I], @Data[0], J));
    end;
    for I := 0 to High(Names) do
    begin
      Line := Names[I] + ':';
      T := Reg.GetDataType(Names[I]);
      Line := Line + ' type ' + IntToStr(Ord(T));
      if Reg.GetDataInfo(Names[I], Info) then Line := Line + ' info ' + IntToStr(Ord(Info.RegData)) + ' ' + IntToStr(Info.DataSize);
      Line := Line + ' size ' + IntToStr(Reg.GetDataSize(Names[I]));
      try
        Line := Line + ' int ' + IntToStr(Reg.ReadInteger(Names[I]));
      except
        on E: Exception do Line := Line + ' int ' + E.ClassName + ' ' + E.Message;
      end;
      try
        Line := Line + ' str [' + Reg.ReadString(Names[I]) + ']';
      except
        on E: Exception do Line := Line + ' str ' + E.ClassName + ' ' + E.Message;
      end;
      try
        FillChar(Buffer, SizeOf(Buffer), 0);
        Line := Line + ' bin ' + IntToStr(Reg.ReadBinaryData(Names[I], Buffer, SizeOf(Buffer))) + ' ' + IntToStr(Buffer[2]);
      except
        on E: Exception do Line := Line + ' bin ' + E.ClassName + ' ' + E.Message;
      end;
      try
        Line := Line + ' int64 ' + IntToStr(Reg.ReadInt64(Names[I]));
      except
        on E: Exception do Line := Line + ' int64 ' + E.ClassName + ' ' + E.Message;
      end;
      WriteLn(Line);
    end;
    Reg.CloseKey;
    WriteLn('deleted ', Reg.DeleteKey(Base), ' ', Reg.KeyExists(Base));
  finally
    Reg.Free;
  end;
end.

(* Output:
0 1 2 3 4 5 6 7 8 9 9 5 6 9 7 8
None set 0
BigEndian set 0
Link set 0
Resources set 0
Full set 0
Requirements set 0
Odd set 0
Dword set 0
Qword set 0
None: type 9 info 9 4 size 4 int ERegistryException Invalid data type for 'None' str ERegistryException Invalid data type for 'None' bin ERegistryException Invalid data type for 'None' int64 ERegistryException Invalid data type for 'None'
BigEndian: type 5 info 5 4 size 4 int -1 str ERegistryException Invalid data type for 'BigEndian' bin ERegistryException Invalid data type for 'BigEndian' int64 4294967295
Link: type 6 info 6 4 size 4 int ERegistryException Invalid data type for 'Link' str ERegistryException Invalid data type for 'Link' bin ERegistryException Invalid data type for 'Link' int64 ERegistryException Invalid data type for 'Link'
Resources: type 0 info 0 4 size 4 int ERegistryException Invalid data type for 'Resources' str ERegistryException Invalid data type for 'Resources' bin 4 255 int64 ERegistryException Invalid data type for 'Resources'
Full: type 0 info 0 4 size 4 int ERegistryException Invalid data type for 'Full' str ERegistryException Invalid data type for 'Full' bin 4 255 int64 ERegistryException Invalid data type for 'Full'
Requirements: type 0 info 0 4 size 4 int ERegistryException Invalid data type for 'Requirements' str ERegistryException Invalid data type for 'Requirements' bin 4 255 int64 ERegistryException Invalid data type for 'Requirements'
Odd: type 0 info 0 4 size 4 int ERegistryException Invalid data type for 'Odd' str ERegistryException Invalid data type for 'Odd' bin 4 255 int64 ERegistryException Invalid data type for 'Odd'
Dword: type 3 info 3 4 size 4 int -1 str ERegistryException Invalid data type for 'Dword' bin ERegistryException Invalid data type for 'Dword' int64 4294967295
Qword: type 8 info 8 8 size 8 int ERegistryException Failed to get data for 'Qword' str ERegistryException Invalid data type for 'Qword' bin ERegistryException Invalid data type for 'Qword' int64 433757354337501183
deleted TRUE FALSE
*)
