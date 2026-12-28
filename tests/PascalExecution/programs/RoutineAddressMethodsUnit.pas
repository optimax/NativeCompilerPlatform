unit RoutineAddressMethodsUnit;
{ The unit of RoutineAddressMethods (TO-DO-PAS "Native Pascal: A TMethod's Code Given a Routine's Address Through a
  Pointer"): a routine of a record of 12 bytes and a real, whose address the unit takes and gives as a Pointer, which the
  program calls through a TMethod, from the unit's source and against its .nlib. }

interface

type
  TSpan = record
    First, Last, Step: Integer;
  end;
  TSpanEvent = function(const S: TSpan; Scale: Double): Int64 of object;

function SpanHandler: Pointer;

implementation

function OnSpan(Self: TObject; const S: TSpan; Scale: Double): Int64;
begin
  WriteLn('  span ', Self.ClassName, ' ', S.First, '..', S.Last, ' by ', S.Step, ' x', Scale:0:1);
  Result := Round((S.Last - S.First) * Scale);
end;

function SpanHandler: Pointer;
begin
  Result := @OnSpan;
end;

end.
