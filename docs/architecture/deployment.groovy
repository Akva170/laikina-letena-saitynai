import com.nomagic.magicdraw.core.Application
import com.nomagic.magicdraw.openapi.uml.ModelElementsManager
import com.nomagic.magicdraw.openapi.uml.PresentationElementsManager
import com.nomagic.magicdraw.openapi.uml.SessionManager
import com.nomagic.magicdraw.uml.DiagramTypeConstants
import com.nomagic.uml2.ext.jmi.helpers.CoreHelper
import java.awt.Rectangle

// Vykdyti per Tools -> Macros, pasirinkus Groovy kalba.
// Sukuriamas naujas paketas. Esami modelio elementai nekeiciami.
def app = Application.getInstance()
def project = app.getProject()
if (project == null) {
    throw new IllegalStateException("Pirma atverk UML projekta.")
}
def sessions = SessionManager.getInstance()
if (sessions.isSessionCreated(project)) {
    throw new IllegalStateException("Pirma uzbaik esama modelio redagavimo sesija.")
}

def factory = project.getElementsFactory()
def model = ModelElementsManager.getInstance()
def presentation = PresentationElementsManager.getInstance()
def createdSession = false

try {
    sessions.createSession(project, "Laikina letena: deployment")
    createdSession = true

    def own = { element, parent, String name ->
        element.setName(name)
        model.addElement(element, parent)
        return element
    }
    def suffix = new java.text.SimpleDateFormat("yyyyMMdd_HHmmss_SSS").format(new Date())
    def pack = own(factory.createPackageInstance(), project.getPrimaryModel(), "Laikina_letena_Deployment_" + suffix)
    def azure = own(factory.createPackageInstance(), pack, "Microsoft Azure - Denmark East")

    def device = own(factory.createDeviceInstance(), pack, "Naudotojo irenginys")
    def browser = own(factory.createExecutionEnvironmentInstance(), device, "Interneto narsykle")
    def service = own(factory.createExecutionEnvironmentInstance(), azure,
        "Azure App Service F1\nlaikina-letena-api-svn45\nASP.NET Core 10")
    def postgres = own(factory.createExecutionEnvironmentInstance(), azure,
        "Azure PostgreSQL Flexible Server\nPostgreSQL 18")

    // Artefaktai kuriami kaip atskiri modelio elementai ir isdestomi vykdymo aplinkose.
    def client = own(factory.createArtifactInstance(), pack, "React klientas\nvykdomas JavaScript")
    def api = own(factory.createArtifactInstance(), azure, "LaikinaLetena.Api.dll\nREST API")
    def web = own(factory.createArtifactInstance(), azure, "wwwroot\nReact HTML, JS, CSS, vaizdai ir sriftai")
    def database = own(factory.createArtifactInstance(), azure, "DB: laikina_letena\nschema: lab1")

    def deploy = { artifact, target ->
        def relation = factory.createDeploymentInstance()
        relation.setName("deployment")
        relation.setLocation(target)
        relation.getDeployedArtifact().add(artifact)
        return relation
    }
    deploy(client, browser)
    deploy(api, service)
    deploy(web, service)
    deploy(database, postgres)

    // CommunicationPath yra UML rysys tarp vykdymo mazgu.
    def communication = { first, second, String name ->
        def relation = own(factory.createCommunicationPathInstance(), pack, name)
        // SmartElementsFactory jau sukuria du asociacijos galus.
        // Ju nepridedame dar karta: priskiriame tipus esamiems galams.
        if (relation.getMemberEnd().size() != 2) {
            throw new IllegalStateException("Tikimasi dvieju asociacijos galu: " + name)
        }
        CoreHelper.setClientElement(relation, first)
        CoreHelper.setSupplierElement(relation, second)
        if (CoreHelper.getClientElement(relation) != first || CoreHelper.getSupplierElement(relation) != second) {
            throw new IllegalStateException("Nepavyko priskirti rysio mazgu: " + name)
        }
        return relation
    }
    def https = communication(browser, service, "HTTPS / JSON - TCP 443")
    def sql = communication(service, postgres, "PostgreSQL / TLS - TCP 5432")

    def diagram = model.createDiagram(DiagramTypeConstants.UML_DEPLOYMENT_DIAGRAM, pack)
    diagram.setName("Laikina letena - UML deployment")
    def diagramView = project.getDiagram(diagram)

    def shape = { element, parentView, int x, int y, int width, int height ->
        def view = presentation.createShapeElement(element, parentView, false)
        presentation.reshapeShapeElement(view, new Rectangle(x, y, width, height))
        return view
    }
    def deviceView = shape(device, diagramView, 30, 150, 300, 330)
    def browserView = shape(browser, deviceView, 50, 220, 260, 230)
    shape(client, browserView, 70, 315, 220, 95)

    def azureView = shape(azure, diagramView, 420, 40, 850, 570)
    def serviceView = shape(service, azureView, 450, 120, 390, 430)
    shape(api, serviceView, 475, 240, 340, 90)
    shape(web, serviceView, 475, 385, 340, 100)
    def postgresView = shape(postgres, azureView, 930, 200, 300, 300)
    shape(database, postgresView, 950, 330, 260, 100)

    // Association galu tvarka gali nesutapti su simboliu sukurimo tvarka.
    // Imami tikrieji modelio galai, kuriu reikalauja createPathElement.
    def connect = { relationship, List views ->
        def clientElement = CoreHelper.getClientElement(relationship)
        def supplierElement = CoreHelper.getSupplierElement(relationship)
        def clientView = views.find { it.getElement() == clientElement }
        def supplierView = views.find { it.getElement() == supplierElement }
        if (clientView == null || supplierView == null) {
            throw new IllegalStateException("Nerasti rysio galu simboliai: " + relationship.getName())
        }
        return presentation.createPathElement(relationship, clientView, supplierView)
    }
    connect(https, [browserView, serviceView])
    connect(sql, [serviceView, postgresView])

    sessions.closeSession(project)
    createdSession = false
    diagramView.open()
    app.getGUILog().log("Sukurta Laikina letena deployment diagrama. Issaugok projekta ir eksportuok diagramos vaizda.")
} catch (Throwable error) {
    if (createdSession && sessions.isSessionCreated(project)) {
        sessions.cancelSession(project)
    }
    app.getGUILog().log("Diagrama nesukurta: " + error.getMessage())
    throw error
}
