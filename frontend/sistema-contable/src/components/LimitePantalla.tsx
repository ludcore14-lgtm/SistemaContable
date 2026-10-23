import {Component} from 'react'
import type {ReactNode} from 'react'

export default class LimitePantalla extends Component<{children:ReactNode;titulo:string},{error:boolean}> {
 state={error:false}
 static getDerivedStateFromError(){return {error:true}}
 render(){
  if(this.state.error)return <main className="app-shell documento-operacion"><section className="inicio-panel" role="alert"><h1>No se pudo mostrar {this.props.titulo}</h1><p>Puedes volver a intentarlo o abrir otra opción del menú.</p><button type="button" onClick={()=>this.setState({error:false})}>Volver a intentar</button></section></main>
  return this.props.children
 }
}
