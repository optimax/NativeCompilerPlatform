  { Delphi's enumerated types of Winapi.ShellScaling, of four bytes, which the metadata gives as integers with constants,
    so that a member is named by its type too (the VCL's TMonitorDpiType.MDT_EFFECTIVE_DPI) and an integer is no value of
    them; MDT_DEFAULT a member of MDT_EFFECTIVE_DPI's value (TO-DO-PAS "Compile VCL: Winapi.CommCtrl's ImageList_EndDrag
    and Winapi.ShellScaling's TMonitorDpiType as Delphi Declares Them"). }
  {$MINENUMSIZE 4}
  MONITOR_DPI_TYPE = (MDT_EFFECTIVE_DPI = 0, MDT_ANGULAR_DPI = 1, MDT_RAW_DPI = 2, MDT_DEFAULT = 0);
  PROCESS_DPI_AWARENESS = (PROCESS_DPI_UNAWARE, PROCESS_SYSTEM_DPI_AWARE, PROCESS_PER_MONITOR_DPI_AWARE);
  {$MINENUMSIZE 1}
