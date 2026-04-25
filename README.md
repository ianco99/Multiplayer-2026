# Multiplayer-2026

TODO-List:


* Find a work around for i++ and index++ in checksums so that I don't call arithmetic cpu module
* Implement Encryption and Decryption of packets
* Modify whole codebase to enable tracking data of MULTIPLE clients. Framework assumes there is only client and server.
* Create generic registry for packettype-uint-netpacket dictionaries
* Important packets dont delete after time
* Unify first and critical packets by always sending IPEndPOint. Be it server's or client's. If it's server's, the server replaces the client's ip when replicating packets to other clients.
* Critical Packets NEVER delete. Right now they get deleted when acknowledged.
* Encryptation and Decryptation only works for one client and one server
* THERE IS NO SAVED IV'S REGISTRY

Requirements:

DONE:
* Encryptation


LEFT:
* Encrypted Checksums
* Checksums verification and declines
* Assembly separation
* Matchmaking
* Matchmaking ELO
* Server Instantiation
* Server Destruction
* Server Re-connect
* Matchmaker re-start
* Cube spawning
* Multiple clients
* Server Authoritative
* Client Authoritative
