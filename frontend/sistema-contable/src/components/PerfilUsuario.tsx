import FirmaMedica from './FirmaMedica'
import {useState} from 'react'
import FotoUsuario from './FotoUsuario'
import ModalOperacion from './ModalOperacion'
import {obtenerSesion,puede} from '../api/sesion'
export default function PerfilUsuario(){const s=obtenerSesion()!,[abierto,setAbierto]=useState(false);return <><button className="perfil-acceso" aria-label="Mi perfil y fotografía" onClick={()=>setAbierto(true)}><FotoUsuario nombre={s.nombre}/><span>{s.nombreUsuario}</span></button>{abierto&&<ModalOperacion titulo="Mi perfil" cerrar={()=>setAbierto(false)}><h3>{s.nombre}</h3><p>Usuario: {s.nombreUsuario}</p><FotoUsuario nombre={s.nombre} editar/>{puede('consultas.medicos')&&<FirmaMedica/>}</ModalOperacion>}</>}
