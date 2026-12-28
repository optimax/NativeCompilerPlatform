unit TypedAddressesUnit;

(* The unit of TypedAddresses: {$T+} at its head types @X in its routines, while the program's are under {$T-}, as
  dcc64 37.0 reads each unit under its own switches. *)

{$T+}

interface

procedure UnitTake(var I: Integer);

implementation

procedure Take(P: Pointer); overload;
begin
  Write(' Pointer');
end;

procedure Take(P: PInteger); overload;
begin
  Write(' PInteger');
end;

procedure UnitTake(var I: Integer);
begin
  Take(@I);
  Take(Addr(I));
end;

end.
