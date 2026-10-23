import { useState } from 'react'
import type { ReactNode } from 'react'
import ModalOperacion from './ModalOperacion'
export default function ModalFormulario({titulo='Formulario',inicialmenteAbierto=false,children}:{titulo?:string;inicialmenteAbierto?:boolean;children:ReactNode}){const [abierto,setAbierto]=useState(inicialmenteAbierto);return <><button type="button" onClick={()=>setAbierto(true)}>{titulo==='Formulario'?'Abrir formulario':titulo}</button>{abierto&&<ModalOperacion titulo={titulo} cerrar={()=>setAbierto(false)}>{children}</ModalOperacion>}</>}
