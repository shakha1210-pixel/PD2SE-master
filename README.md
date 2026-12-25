PAYDAY 2 Save Editor
===================
This is a save editor for the PAYDAY 2 video game, it currently only supports the retail version on PC.  All data types, encryption, hashing, and encoding have been reversed and re-implemented. This tool can rebuild the entire save file and it's data.  

Usage:

    // decrypt save file
    PD2SE.exe -i save000.sav -o output.sav 
    
    // re-encrypt save file
    PD2SE.exe -i output.sav -e true -o newsave.sav 
    
    // display help
    PD2SE.exe --help 
