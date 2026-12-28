program RTLConsts;
{ System.RTLConsts and System.SysConst (TO-DO-PAS "Compile VCL: System.RTLConsts and System.SysConst"): the resource strings
  the VCL names, used by their qualified and their bare names and formatted; the run-time library's units raise their
  messages from there: a component's name, invalid and taken, a bits' index, a bucket list's
  duplicate, a date that does not exist. }
{$APPTYPE CONSOLE}

uses
  System.SysUtils, System.Classes, System.Contnrs, System.RTLConsts, System.SysConst;

procedure Show(E: Exception);
begin
  Writeln(E.ClassName, ': ', E.Message);
end;

var
  Owner, A, B: TComponent;
  Bits: TBits;
  Buckets: TBucketList;
begin
  Writeln(Format(SListIndexError, [7]));
  Writeln(Format(System.RTLConsts.SAssignError, ['TFont', 'TBrush']));
  Writeln(SGridTooLarge, ' / ', SMaskEditErr, ' / ', SNotPrinting);
  Writeln(Format(SInvalidRegType, ['Key']), ' / ', Format(SIniFileWriteError, ['x.ini']));
  Writeln(System.SysConst.SDateEncodeError, ' / ', Length(SCantWriteResourceStreamError));
  Owner := TComponent.Create(nil);
  try
    A := TComponent.Create(Owner);
    A.Name := 'First';
    try
      A.Name := '2nd';
    except
      on E: Exception do Show(E);
    end;
    B := TComponent.Create(Owner);
    try
      B.Name := 'First';
    except
      on E: Exception do Show(E);
    end;
  finally
    Owner.Free;
  end;
  Bits := TBits.Create;
  try
    try
      Bits[-1] := True;
    except
      on E: Exception do Show(E);
    end;
  finally
    Bits.Free;
  end;
  Buckets := TBucketList.Create;
  try
    Buckets.Add(Pointer(16), nil);
    try
      Buckets.Add(Pointer(16), nil);
    except
      on E: Exception do Show(E);
    end;
  finally
    Buckets.Free;
  end;
  try
    EncodeDate(2026, 2, 30);
  except
    on E: Exception do Show(E);
  end;
end.

(* Output:
List index out of bounds (7)
Cannot assign a TFont to a TBrush
Grid too large for operation / Invalid input value.  Use escape key to abandon changes / Printer is not currently printing
Invalid data type for 'Key' / Unable to write to x.ini
Invalid argument to date encode / 42
EComponentError: ''2nd'' is not a valid component name
EComponentError: A component named First already exists
EBitsError: Bits index out of range
EListError: List does not allow duplicates ($010)
EConvertError: Invalid argument to date encode
*)
